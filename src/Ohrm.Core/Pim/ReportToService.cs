using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Pim;

public sealed record ReportToInput(int? OtherEmpNumber, int? ReportingMethodId);

public sealed record ReportToView(SupervisorRef Employee, IdName ReportingMethod, bool Terminated);

// ------------------------------------------------------------------------------------------------------------------------
// Supervisor / subordinate relations (hs_hr_emp_reportto). The same service serves both directions: "other" is the supervisor when
// listing the supervisors of an employee and the subordinate when listing the subordinates.
// Rules: both employees must exist, not be purged and (for the other side) not be terminated; no self-reporting; one relation per pair
// (the reporting method is part of the primary key, so changing it replaces the row); no loops in the chain (checked over the whole chain,
// stronger than a direct reverse-pair check); the reporting method must exist. Delete removes the relations with the given other employees.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class ReportToService
{
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "name", "reportingMethod" };

    private readonly OhrmDbContext _db;
    private readonly EmployeeAccessService _access;

    public ReportToService(OhrmDbContext db, EmployeeAccessService access)
    {
        _db = db;
        _access = access;
    }

    private static string Group(bool supervisors) => supervisors ? PimDataGroups.Supervisor : PimDataGroups.Subordinate;

    public async Task<PagedResult<ReportToView>> ListAsync(Actor actor, int empNumber, bool supervisors, ListQuery q, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, Group(supervisors), empNumber, Operation.Read, ct);
        IQueryable<ReportTo> query = _db.ReportTos.AsNoTracking();
        query = supervisors ? query.Where(r => r.ErepSubEmpNumber == empNumber) : query.Where(r => r.ErepSupEmpNumber == empNumber);
        var total = await query.CountAsync(ct);

        if (q.SortField == "reportingMethod")
        {
            query = q.Descending ? query.OrderByDescending(r => r.ReportingMethod.Name) : query.OrderBy(r => r.ReportingMethod.Name);
        }
        else if (supervisors)
        {
            query = q.Descending ? query.OrderByDescending(r => r.Supervisor.FirstName).ThenByDescending(r => r.Supervisor.LastName) : query.OrderBy(r => r.Supervisor.FirstName).ThenBy(r => r.Supervisor.LastName);
        }
        else
        {
            query = q.Descending ? query.OrderByDescending(r => r.Subordinate.FirstName).ThenByDescending(r => r.Subordinate.LastName) : query.OrderBy(r => r.Subordinate.FirstName).ThenBy(r => r.Subordinate.LastName);
        }
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.Include(r => r.Supervisor).Include(r => r.Subordinate).Include(r => r.ReportingMethod).ToListAsync(ct);
        return new PagedResult<ReportToView>(rows.Select(r => ToView(r, supervisors)).ToList(), total);
    }

    public async Task<ReportToView> AddAsync(Actor actor, int empNumber, bool supervisors, ReportToInput input, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, Group(supervisors), empNumber, Operation.Create, ct);
        var other = await ValidateAsync(empNumber, supervisors, input, replacing: false, ct);
        var (sup, sub) = supervisors ? (other, empNumber) : (empNumber, other);
        _db.ReportTos.Add(new ReportTo { ErepSupEmpNumber = sup, ErepSubEmpNumber = sub, ErepReportingMode = input.ReportingMethodId!.Value });
        await _db.SaveChangesAsync(ct);
        return await GetAsync(sup, sub, supervisors, ct);
    }

    /// <summary>Changes the reporting method of an existing relation with <paramref name="otherEmpNumber"/>.</summary>
    public async Task<ReportToView> UpdateAsync(Actor actor, int empNumber, int otherEmpNumber, bool supervisors, int? reportingMethodId, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, Group(supervisors), empNumber, Operation.Update, ct);
        var (sup, sub) = supervisors ? (otherEmpNumber, empNumber) : (empNumber, otherEmpNumber);
        var existing = await _db.ReportTos.Where(r => r.ErepSupEmpNumber == sup && r.ErepSubEmpNumber == sub).ToListAsync(ct);
        if (existing.Count == 0)
        {
            throw new NotFoundApiException();
        }
        var errors = new FieldErrors();
        if (reportingMethodId == null)
        {
            errors.Add("reportingMethodId", "Required");
        }
        errors.ThrowIfAny();
        if (!await _db.ReportingMethods.AnyAsync(m => m.Id == reportingMethodId, ct))
        {
            throw new InvalidParamApiException("reportingMethodId", "Invalid");
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        _db.ReportTos.RemoveRange(existing);
        await _db.SaveChangesAsync(ct);
        _db.ReportTos.Add(new ReportTo { ErepSupEmpNumber = sup, ErepSubEmpNumber = sub, ErepReportingMode = reportingMethodId!.Value });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await GetAsync(sup, sub, supervisors, ct);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(Actor actor, int empNumber, bool supervisors, IReadOnlyList<int> otherEmpNumbers, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, Group(supervisors), empNumber, Operation.Delete, ct);
        var others = otherEmpNumbers.ToList();
        var rows = supervisors
            ? await _db.ReportTos.Where(r => r.ErepSubEmpNumber == empNumber && others.Contains(r.ErepSupEmpNumber)).ToListAsync(ct)
            : await _db.ReportTos.Where(r => r.ErepSupEmpNumber == empNumber && others.Contains(r.ErepSubEmpNumber)).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        _db.ReportTos.RemoveRange(rows);
        await _db.SaveChangesAsync(ct);
        return rows.Select(r => supervisors ? r.ErepSupEmpNumber : r.ErepSubEmpNumber).Distinct().ToList();
    }

    private async Task<ReportToView> GetAsync(int sup, int sub, bool supervisors, CancellationToken ct)
    {
        var row = await _db.ReportTos.AsNoTracking().Include(r => r.Supervisor).Include(r => r.Subordinate).Include(r => r.ReportingMethod)
            .FirstAsync(r => r.ErepSupEmpNumber == sup && r.ErepSubEmpNumber == sub, ct);
        return ToView(row, supervisors);
    }

    private static ReportToView ToView(ReportTo r, bool supervisors)
    {
        var e = supervisors ? r.Supervisor : r.Subordinate;
        return new ReportToView(
            new SupervisorRef(e.EmpNumber, e.FirstName, e.MiddleName, e.LastName),
            new IdName(r.ReportingMethod.Id, r.ReportingMethod.Name),
            e.TerminationId != null);
    }

    private async Task<int> ValidateAsync(int empNumber, bool supervisors, ReportToInput input, bool replacing, CancellationToken ct)
    {
        var field = supervisors ? "supervisorEmpNumber" : "subordinateEmpNumber";
        var errors = new FieldErrors();
        if (input.OtherEmpNumber == null)
        {
            errors.Add(field, "Required");
        }
        if (input.ReportingMethodId == null)
        {
            errors.Add("reportingMethodId", "Required");
        }
        errors.ThrowIfAny();

        var other = input.OtherEmpNumber!.Value;
        if (other == empNumber)
        {
            throw new InvalidParamApiException(field, "Cannot report to self");
        }
        if (!await _db.Employees.AnyAsync(e => e.EmpNumber == empNumber && e.PurgedAt == null, ct))
        {
            throw new NotFoundApiException();
        }
        if (!await _db.Employees.AnyAsync(e => e.EmpNumber == other && e.PurgedAt == null && e.TerminationId == null, ct))
        {
            errors.Add(field, "Invalid");
        }
        if (!await _db.ReportingMethods.AnyAsync(m => m.Id == input.ReportingMethodId, ct))
        {
            errors.Add("reportingMethodId", "Invalid");
        }
        errors.ThrowIfAny();

        var (sup, sub) = supervisors ? (other, empNumber) : (empNumber, other);
        if (!replacing && await _db.ReportTos.AnyAsync(r => r.ErepSupEmpNumber == sup && r.ErepSubEmpNumber == sub, ct))
        {
            throw new InvalidParamApiException(field, "Already exists");
        }
        var chain = await _access.SubordinateChainAsync(sub, ct);
        if (chain.Contains(sup))
        {
            throw new BadRequestApiException("Cannot create a circular reporting line");
        }
        return other;
    }
}
