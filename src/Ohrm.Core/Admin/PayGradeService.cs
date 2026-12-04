using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

// ------------------------------------------------------------------------------------------------------------------------
// Pay grades (name <= 60, unique) and the currencies with a salary range allowed for each grade.
// Currency range: both ends optional, 0..1,000,000,000, and max >= min when both are given. One row per (grade, currency).
// Deleting a grade removes its currency rows; a grade that is referenced elsewhere (employee salaries) cannot be deleted.
// ------------------------------------------------------------------------------------------------------------------------
public sealed record PayGradeCurrencyInput(string? CurrencyId, double? MinSalary, double? MaxSalary);

public sealed record PayGradeCurrencyView(string CurrencyId, string CurrencyName, double? MinSalary, double? MaxSalary);

public sealed class PayGradeService
{
    public const int NameMax = 60;
    public const double SalaryMax = 1_000_000_000;
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "name" };
    public static readonly IReadOnlyCollection<string> CurrencySortFields = new[] { "name" };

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

    public async Task<PayGradeCurrencyView> AddCurrencyAsync(int payGradeId, PayGradeCurrencyInput input, CancellationToken ct = default)
    {
        await RequireGradeAsync(payGradeId, ct);
        var errors = ValidateRange(input);
        errors.RequireString("currencyId", input.CurrencyId, 3);
        errors.ThrowIfAny();

        var currencyId = input.CurrencyId!.Trim();
        if (!await _db.CurrencyTypes.AnyAsync(c => c.Id == currencyId, ct))
        {
            errors.Add("currencyId", "Invalid");
        }
        else if (await _db.PayGradeCurrencies.AnyAsync(c => c.PayGradeId == payGradeId && c.CurrencyId == currencyId, ct))
        {
            errors.Add("currencyId", "Already exists");
        }
        errors.ThrowIfAny();

        _db.PayGradeCurrencies.Add(new PayGradeCurrency { PayGradeId = payGradeId, CurrencyId = currencyId, MinSalary = input.MinSalary, MaxSalary = input.MaxSalary });
        await _db.SaveChangesAsync(ct);
        return await GetCurrencyAsync(payGradeId, currencyId, ct);
    }

    /// <summary>Changes the salary range; the currency itself is the key and cannot be changed.</summary>
    public async Task<PayGradeCurrencyView> UpdateCurrencyAsync(int payGradeId, string currencyId, PayGradeCurrencyInput input, CancellationToken ct = default)
    {
        var row = await _db.PayGradeCurrencies.FirstOrDefaultAsync(c => c.PayGradeId == payGradeId && c.CurrencyId == currencyId, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        ValidateRange(input).ThrowIfAny();
        row.MinSalary = input.MinSalary;
        row.MaxSalary = input.MaxSalary;
        await _db.SaveChangesAsync(ct);
        return await GetCurrencyAsync(payGradeId, currencyId, ct);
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
    public async Task<IReadOnlyList<NameStringView>> AllowedCurrenciesAsync(int payGradeId, CancellationToken ct = default)
    {
        await RequireGradeAsync(payGradeId, ct);
        var used = _db.PayGradeCurrencies.Where(c => c.PayGradeId == payGradeId).Select(c => c.CurrencyId);
        var rows = await _db.CurrencyTypes.AsNoTracking().Where(c => !used.Contains(c.Id)).OrderBy(c => c.Name).ToListAsync(ct);
        return rows.Select(c => new NameStringView(c.Id, c.Name)).ToList();
    }

    private static FieldErrors ValidateRange(PayGradeCurrencyInput i)
    {
        var errors = new FieldErrors();
        CheckSalary(errors, "minSalary", i.MinSalary);
        CheckSalary(errors, "maxSalary", i.MaxSalary);
        if (!errors.Any && i.MinSalary != null && i.MaxSalary != null && i.MaxSalary < i.MinSalary)
        {
            errors.Add("maxSalary", "Should be greater than or equal to the minimum salary");
        }
        return errors;
    }

    private static void CheckSalary(FieldErrors errors, string field, double? value)
    {
        if (value == null)
        {
            return;
        }
        if (double.IsNaN(value.Value) || value < 0 || value > SalaryMax)
        {
            errors.Add(field, "Should be between 0 and " + SalaryMax.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    private static PayGradeCurrencyView ToView(PayGradeCurrency c)
    {
        return new PayGradeCurrencyView(c.CurrencyId, c.CurrencyType?.Name ?? string.Empty, c.MinSalary, c.MaxSalary);
    }
}

/// <summary>An id that is a string (currency code) with its name.</summary>
public sealed record NameStringView(string Id, string Name);
