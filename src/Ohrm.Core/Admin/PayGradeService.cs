using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

// ------------------------------------------------------------------------------------------------------------------------
// Pay grades (OrangeHRM 5.9.1 PayGradeAPI): name required <= 100 and unique, sortable by pg.name.
// Currencies of a grade (PayGradeCurrencyAPI): POST and PUT are both an UPSERT on (grade, currency); salaries are optional numbers below
// 1,000,000,000 with at most 2 decimals; when minSalary is given and is not 0, maxSalary must be greater than it (400
// "Min salary should be less than max salary"). Allowed currencies = currency types not yet used by the grade (sort ct.id / ct.name).
// Deleting a grade also removes its currency rows; a grade still referenced elsewhere (employee salaries) cannot be deleted.
// ------------------------------------------------------------------------------------------------------------------------
public sealed record PayGradeCurrencyInput(string? CurrencyId, double? MinSalary, double? MaxSalary);

public sealed record CurrencyTypeRef(string Id, string Name);

public sealed record PayGradeCurrencyView(double? MinSalary, double? MaxSalary, CurrencyTypeRef CurrencyType);

public sealed record CurrencyTypeView(string Id, int Code, string Name);

public sealed class PayGradeService
{
    public const int NameMax = 100;
    public const double SalaryMax = 1_000_000_000;
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "pg.name" };
    public static readonly IReadOnlyCollection<string> CurrencySortFields = new[] { "ct.name" };
    public static readonly IReadOnlyCollection<string> AllowedCurrencySortFields = new[] { "ct.id", "ct.name" };

    private readonly OhrmDbContext _db;

    public PayGradeService(OhrmDbContext db)
    {
        _db = db;
    }

    // ---- pay grades --------------------------------------------------------------------------------------------------

    public async Task<PagedResult<NameView>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        IQueryable<PayGrade> query = _db.PayGrades.AsNoTracking();
        var total = await query.CountAsync(ct);
        query = q.Descending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name);
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.ToListAsync(ct);
        return new PagedResult<NameView>(rows.Select(p => new NameView(p.Id, p.Name ?? string.Empty)).ToList(), total);
    }

    public async Task<NameView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.PayGrades.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        return new NameView(row.Id, row.Name ?? string.Empty);
    }

    public async Task<NameView> CreateAsync(NameInput input, CancellationToken ct = default)
    {
        await ValidateNameAsync(input, null, ct);
        var entity = new PayGrade { Name = input.Name!.Trim() };
        _db.PayGrades.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new NameView(entity.Id, entity.Name ?? string.Empty);
    }

    public async Task<NameView> UpdateAsync(int id, NameInput input, CancellationToken ct = default)
    {
        var entity = await _db.PayGrades.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateNameAsync(input, id, ct);
        entity.Name = input.Name!.Trim();
        await _db.SaveChangesAsync(ct);
        return new NameView(entity.Id, entity.Name ?? string.Empty);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        var rows = await _db.PayGrades.Where(p => idList.Contains(p.Id)).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        var currencies = await _db.PayGradeCurrencies.Where(c => idList.Contains(c.PayGradeId)).ToListAsync(ct);
        _db.PayGradeCurrencies.RemoveRange(currencies);
        _db.PayGrades.RemoveRange(rows);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BadRequestApiException("Cannot delete: the record is in use");
        }
        return rows.Select(r => r.Id).ToList();
    }

    private async Task ValidateNameAsync(NameInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMax);
        errors.ThrowIfAny();

        var name = input.Name!.Trim();
        if (await _db.PayGrades.AnyAsync(p => p.Name == name && (ignoreId == null || p.Id != ignoreId), ct))
        {
            errors.Add("name", "Already exists");
            errors.ThrowIfAny();
        }
    }

    // ---- currencies of a pay grade -----------------------------------------------------------------------------------

    private async Task RequireGradeAsync(int payGradeId, CancellationToken ct)
    {
        if (!await _db.PayGrades.AnyAsync(p => p.Id == payGradeId, ct))
        {
            throw new NotFoundApiException();
        }
    }

    public async Task<PagedResult<PayGradeCurrencyView>> ListCurrenciesAsync(int payGradeId, ListQuery q, CancellationToken ct = default)
    {
        await RequireGradeAsync(payGradeId, ct);
        IQueryable<PayGradeCurrency> query = _db.PayGradeCurrencies.AsNoTracking().Where(c => c.PayGradeId == payGradeId);
        var total = await query.CountAsync(ct);
        query = q.Descending ? query.OrderByDescending(c => c.CurrencyType.Name) : query.OrderBy(c => c.CurrencyType.Name);
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.Include(c => c.CurrencyType).ToListAsync(ct);
        return new PagedResult<PayGradeCurrencyView>(rows.Select(ToView).ToList(), total);
    }

    public async Task<PayGradeCurrencyView> GetCurrencyAsync(int payGradeId, string currencyId, CancellationToken ct = default)
    {
        var row = await _db.PayGradeCurrencies.AsNoTracking().Include(c => c.CurrencyType)
            .FirstOrDefaultAsync(c => c.PayGradeId == payGradeId && c.CurrencyId == currencyId, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        return ToView(row);
    }

    /// <summary>POST and PUT of the original API: create the (grade, currency) row, or update its salaries when it already exists.</summary>
    public async Task<PayGradeCurrencyView> SaveCurrencyAsync(int payGradeId, string? currencyId, PayGradeCurrencyInput input, CancellationToken ct = default)
    {
        var errors = ValidateRange(input);
        errors.RequireString("currencyId", currencyId, 3);
        errors.ThrowIfAny();
        if (input.MinSalary != null && input.MinSalary != 0 && (input.MaxSalary == null || input.MaxSalary <= input.MinSalary))
        {
            throw new BadRequestApiException("Min salary should be less than max salary");
        }
        var id = currencyId!;
        if (!await _db.PayGrades.AnyAsync(p => p.Id == payGradeId, ct) || !await _db.CurrencyTypes.AnyAsync(c => c.Id == id, ct))
        {
            throw new NotFoundApiException();
        }
        var row = await _db.PayGradeCurrencies.FirstOrDefaultAsync(c => c.PayGradeId == payGradeId && c.CurrencyId == id, ct);
        if (row == null)
        {
            row = new PayGradeCurrency { PayGradeId = payGradeId, CurrencyId = id };
            _db.PayGradeCurrencies.Add(row);
        }
        row.MinSalary = input.MinSalary;
        row.MaxSalary = input.MaxSalary;
        await _db.SaveChangesAsync(ct);
        return await GetCurrencyAsync(payGradeId, id, ct);
    }

    public async Task<IReadOnlyList<string>> DeleteCurrenciesAsync(int payGradeId, IReadOnlyList<string> currencyIds, CancellationToken ct = default)
    {
        var ids = currencyIds.ToList();
        var rows = await _db.PayGradeCurrencies.Where(c => c.PayGradeId == payGradeId && ids.Contains(c.CurrencyId)).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        _db.PayGradeCurrencies.RemoveRange(rows);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BadRequestApiException("Cannot delete: the record is in use");
        }
        return rows.Select(r => r.CurrencyId).ToList();
    }

    /// <summary>Currencies that can still be added to the grade (PayGradeAllowedCurrencyAPI).</summary>
    public async Task<PagedResult<CurrencyTypeView>> AllowedCurrenciesAsync(int payGradeId, ListQuery q, CancellationToken ct = default)
    {
        IQueryable<CurrencyType> query = _db.CurrencyTypes.AsNoTracking()
            .Where(c => !_db.PayGradeCurrencies.Any(p => p.PayGradeId == payGradeId && p.CurrencyId == c.Id));
        var total = await query.CountAsync(ct);
        query = q.SortField == "ct.id"
            ? (q.Descending ? query.OrderByDescending(c => c.Id) : query.OrderBy(c => c.Id))
            : (q.Descending ? query.OrderByDescending(c => c.Name) : query.OrderBy(c => c.Name));
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.ToListAsync(ct);
        return new PagedResult<CurrencyTypeView>(rows.Select(c => new CurrencyTypeView(c.Id, c.Code, c.Name)).ToList(), total);
    }

    private static FieldErrors ValidateRange(PayGradeCurrencyInput i)
    {
        var errors = new FieldErrors();
        CheckSalary(errors, "minSalary", i.MinSalary);
        CheckSalary(errors, "maxSalary", i.MaxSalary);
        return errors;
    }

    private static void CheckSalary(FieldErrors errors, string field, double? value)
    {
        if (value == null)
        {
            return;
        }
        if (double.IsNaN(value.Value) || double.IsInfinity(value.Value) || value >= SalaryMax)
        {
            errors.Add(field, "Should be less than " + SalaryMax.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
        }
        else if ((decimal)value.Value != Math.Round((decimal)value.Value, 2))
        {
            errors.Add(field, "Should have at most 2 decimal places");
        }
    }

    private static PayGradeCurrencyView ToView(PayGradeCurrency c)
    {
        return new PayGradeCurrencyView(c.MinSalary, c.MaxSalary, new CurrencyTypeRef(c.CurrencyId, c.CurrencyType?.Name ?? string.Empty));
    }
}

