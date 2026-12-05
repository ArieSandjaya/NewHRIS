using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Pim;

public sealed record ReportToInput(int? OtherEmpNumber, int? ReportingMethodId);

public sealed record ReportToEmployee(int EmpNumber, string FirstName, string LastName, string? MiddleName, int? TerminationId);

/// <summary>EmployeeSupervisorModel / EmployeeSubordinateModel: the other employee is nested under "supervisor" or "subordinate".</summary>
public sealed record SupervisorLink(ReportToEmployee Supervisor, IdName ReportingMethod);

public sealed record SubordinateLink(ReportToEmployee Subordinate, IdName ReportingMethod);

// ------------------------------------------------------------------------------------------------------------------------
// Supervisor / subordinate relations (hs_hr_emp_reportto), following OrangeHRM 5.9.1 EmployeeSupervisorAPI and
// EmployeeSubordinateAPI. The only checks of the original: the employee in the route and the other employee (body "empNumber") must be
// accessible (422), reportingMethodId must be a positive number. There is no check for self, duplicates, loops or terminated employees.
// The reporting method is part of the primary key, so changing it replaces the row. Sort fields: supervisor.lastName / subordinate.lastName.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class ReportToService
{
    private readonly OhrmDbContext _db;
    private readonly EmployeeAccessService _access;

    public ReportToService(OhrmDbContext db, EmployeeAccessService access)
    {
        _db = db;
        _access = access;
    }

    public static string SortField(bool supervisors) => supervisors ? "supervisor.lastName" : "subordinate.lastName";

    private IQueryable<ReportTo> Links(int empNumber, bool supervisors)
    {
        var query = _db.ReportTos.AsNoTracking().AsQueryable();
        return supervisors ? query.Where(r => r.ErepSubEmpNumber == empNumber) : query.Where(r => r.ErepSupEmpNumber == empNumber);
    }

    public async Task<PagedResult<object>> ListAsync(Actor actor, int empNumber, bool supervisors, ListQuery q, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var query = Links(empNumber, supervisors);
        var total = await query.CountAsync(ct);
        query = supervisors
            ? (q.Descending ? query.OrderByDescending(r => r.Supervisor.LastName) : query.OrderBy(r => r.Supervisor.LastName))
            : (q.Descending ? query.OrderByDescending(r => r.Subordinate.LastName) : query.OrderBy(r => r.Subordinate.LastName));
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.Include(r => r.Supervisor).Include(r => r.Subordinate).Include(r => r.ReportingMethod).ToListAsync(ct);
        return new PagedResult<object>(rows.Select(r => ToView(r, supervisors)).ToList(), total);
    }

    public async Task<object> GetAsync(Actor actor, int empNumber, int otherEmpNumber, bool supervisors, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var row = await Links(empNumber, supervisors).Include(r => r.Supervisor).Include(r => r.Subordinate).Include(r => r.ReportingMethod)
            .FirstOrDefaultAsync(r => (supervisors ? r.ErepSupEmpNumber : r.ErepSubEmpNumber) == otherEmpNumber, ct);
        return row == null ? throw new NotFoundApiException() : ToView(row, supervisors);
    }

    public async Task<object> AddAsync(Actor actor, int empNumber, bool supervisors, ReportToInput input, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        if (input.OtherEmpNumber is null or <= 0)
        {
            errors.Add("empNumber", "Required");
        }
        if (input.ReportingMethodId is null or <= 0)
        {
            errors.Add("reportingMethodId", "Required");
        }
        errors.ThrowIfAny();
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        await _access.RequireAccessibleAsync(actor, input.OtherEmpNumber!.Value, "empNumber", ct);
        if (!await _db.ReportingMethods.AnyAsync(m => m.Id == input.ReportingMethodId, ct))
        {
            throw new InvalidParamApiException("reportingMethodId", "Invalid");
        }
        var (sup, sub) = supervisors ? (input.OtherEmpNumber.Value, empNumber) : (empNumber, input.OtherEmpNumber.Value);
        _db.ReportTos.Add(new ReportTo { ErepSupEmpNumber = sup, ErepSubEmpNumber = sub, ErepReportingMode = input.ReportingMethodId!.Value });
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BadRequestApiException("The relation already exists");
        }
        return await GetAsync(actor, empNumber, input.OtherEmpNumber.Value, supervisors, ct);
    }

    /// <summary>PUT /supervisors/{id} or /subordinates/{id}: sets the reporting method of the existing relation.</summary>
    public async Task<object> UpdateAsync(Actor actor, int empNumber, int otherEmpNumber, bool supervisors, int? reportingMethodId, CancellationToken ct = default)
    {
        if (reportingMethodId is null or <= 0)
        {
            throw new InvalidParamApiException("reportingMethodId", "Required");
        }
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var (sup, sub) = supervisors ? (otherEmpNumber, empNumber) : (empNumber, otherEmpNumber);
        var existing = await _db.ReportTos.Where(r => r.ErepSupEmpNumber == sup && r.ErepSubEmpNumber == sub).ToListAsync(ct);
        if (existing.Count == 0)
        {
            throw new NotFoundApiException();
        }
        if (!await _db.ReportingMethods.AnyAsync(m => m.Id == reportingMethodId, ct))
        {
            throw new InvalidParamApiException("reportingMethodId", "Invalid");
        }
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        _db.ReportTos.RemoveRange(existing);
        await _db.SaveChangesAsync(ct);
        _db.ReportTos.Add(new ReportTo { ErepSupEmpNumber = sup, ErepSubEmpNumber = sub, ErepReportingMode = reportingMethodId.Value });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await GetAsync(actor, empNumber, otherEmpNumber, supervisors, ct);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(Actor actor, int empNumber, bool supervisors, IReadOnlyList<int> otherEmpNumbers, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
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

    /// <summary>GET /report-to/allowed: the accessible employees minus the employee, its supervisors and its subordinates.</summary>
    public async Task<PagedResult<EmployeeBasic>> AllowedAsync(Actor actor, int empNumber, ListQuery q, string? nameOrId, EmployeeService employees, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var taken = await _db.ReportTos.AsNoTracking().Where(r => r.ErepSupEmpNumber == empNumber || r.ErepSubEmpNumber == empNumber)
            .Select(r => r.ErepSupEmpNumber == empNumber ? r.ErepSubEmpNumber : r.ErepSupEmpNumber).ToListAsync(ct);
        taken.Add(empNumber);
        var scope = await _access.GetScopeAsync(actor, ct);
        return await employees.ListExcludingAsync(q, nameOrId, scope, taken, ct);
    }

    private static object ToView(ReportTo r, bool supervisors)
    {
        var e = supervisors ? r.Supervisor : r.Subordinate;
        var other = new ReportToEmployee(e.EmpNumber, e.FirstName, e.LastName, e.MiddleName, e.TerminationId);
        var method = new IdName(r.ReportingMethod.Id, r.ReportingMethod.Name);
        return supervisors ? new SupervisorLink(other, method) : new SubordinateLink(other, method);
    }
}
