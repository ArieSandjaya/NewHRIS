using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authentication;
using Ohrm.Core.Authorization;
using Ohrm.Domain;

namespace Ohrm.Core.Pim;

/// <summary>The employees an actor may see: everybody (<see cref="All"/>) or an explicit set.</summary>
public sealed record EmployeeScope(bool All, IReadOnlySet<int> EmpNumbers)
{
    public bool Contains(int empNumber) => All || EmpNumbers.Contains(empNumber);
}

/// <summary>
/// Data-level access to employees, following OrangeHRM 5.9.1: the "IN_ACCESSIBLE_EMP_NUMBERS" rule and the role classes.
/// An employee is accessible when it is the signed-in user's own record, or its number is in the union of the ids given by each role:
/// Admin = every employee that is not purged (terminated ones included), Supervisor = the DIRECT subordinates of the user (no chain),
/// ESS and the other roles = none. Permissions per data group (and the <c>self</c> flag) are only used by the API gate, not here.
/// A refused employee is a validation error (422), not a 403.
/// </summary>
public sealed class EmployeeAccessService
{
    private readonly OhrmDbContext _db;

    public EmployeeAccessService(OhrmDbContext db)
    {
        _db = db;
    }

    /// <summary>Employees reachable through the roles (not counting the user's own record).</summary>
    public async Task<EmployeeScope> GetScopeAsync(Actor actor, CancellationToken ct = default)
    {
        var all = false;
        var set = new HashSet<int>();
        foreach (var role in actor.Roles)
        {
            if (role == RoleNames.Admin)
            {
                all = true;
            }
            else if (role == RoleNames.Supervisor && actor.OwnEmpNumber != null)
            {
                var own = actor.OwnEmpNumber.Value;
                var direct = await _db.ReportTos.AsNoTracking().Where(r => r.ErepSupEmpNumber == own).Select(r => r.ErepSubEmpNumber).ToListAsync(ct);
                set.UnionWith(direct);
            }
        }
        return new EmployeeScope(all, set);
    }

    /// <summary>True when the employee is the user's own record or in the scope (for "all", the employee must also exist and not be purged).</summary>
    public async Task<bool> IsAccessibleAsync(Actor actor, int empNumber, CancellationToken ct = default)
    {
        if (empNumber <= 0)
        {
            return false;
        }
        if (actor.IsSelf(empNumber))
        {
            return true;
        }
        var scope = await GetScopeAsync(actor, ct);
        if (scope.EmpNumbers.Contains(empNumber))
        {
            return true;
        }
        return scope.All && await _db.Employees.AnyAsync(e => e.EmpNumber == empNumber && e.PurgedAt == null, ct);
    }

    /// <summary>The IN_ACCESSIBLE_EMP_NUMBERS rule: a 422 on <paramref name="field"/> when the employee is not accessible.</summary>
    public async Task RequireAccessibleAsync(Actor actor, int empNumber, string field = "empNumber", CancellationToken ct = default)
    {
        if (!await IsAccessibleAsync(actor, empNumber, ct))
        {
            throw new InvalidParamApiException(field, "Invalid");
        }
    }

    /// <summary>areEntitiesAccessible: every id is in the scope (the user's own record does not count here).</summary>
    public async Task<bool> AreAccessibleAsync(Actor actor, IReadOnlyCollection<int> empNumbers, CancellationToken ct = default)
    {
        var scope = await GetScopeAsync(actor, ct);
        if (scope.All)
        {
            return true;
        }
        return empNumbers.All(scope.EmpNumbers.Contains);
    }
}
