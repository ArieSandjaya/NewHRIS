using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authentication;
using Ohrm.Core.Authorization;
using Ohrm.Domain;

namespace Ohrm.Core.Pim;

/// <summary>Data-group names (ohrm_data_group.name) used by the PIM endpoints.</summary>
public static class PimDataGroups
{
    public const string Employee = "apiv2_pim_employee";
    public const string PersonalDetail = "apiv2_pim_employee_personal_detail";
    public const string JobDetail = "apiv2_pim_employee_job_detail";
    public const string Termination = "apiv2_pim_employee_termination";
    public const string Supervisor = "apiv2_pim_report_to_supervisor";
    public const string Subordinate = "apiv2_pim_report_to_subordinate";
}

public enum Operation
{
    Read,
    Create,
    Update,
    Delete,
}

/// <summary>The signed-in user together with the full (computed) role set of the request.</summary>
public sealed record Actor(AuthUser User, IReadOnlyList<string> Roles)
{
    public int? OwnEmpNumber => User.EmpNumber is > 0 ? User.EmpNumber : null;

    public bool IsSelf(int empNumber) => OwnEmpNumber == empNumber;
}

/// <summary>The employees an actor may see: everybody (<see cref="All"/>) or an explicit set.</summary>
public sealed record EmployeeScope(bool All, IReadOnlySet<int> EmpNumbers)
{
    public bool Contains(int empNumber) => All || EmpNumbers.Contains(empNumber);
}

/// <summary>Pure graph rules for the supervisor/subordinate relation (edges are (supervisor, subordinate)).</summary>
public static class ReportingHierarchy
{
    /// <summary>All direct and indirect subordinates of <paramref name="root"/>; safe against cycles in bad data.</summary>
    public static HashSet<int> Subordinates(IEnumerable<(int Supervisor, int Subordinate)> edges, int root)
    {
        var children = edges.GroupBy(e => e.Supervisor).ToDictionary(g => g.Key, g => g.Select(e => e.Subordinate).ToList());
        var result = new HashSet<int>();
        var queue = new Queue<int>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!children.TryGetValue(current, out var subs))
            {
                continue;
            }
            foreach (var s in subs)
            {
                if (s != root && result.Add(s))
                {
                    queue.Enqueue(s);
                }
            }
        }
        return result;
    }

    /// <summary>True when making <paramref name="supervisor"/> the supervisor of <paramref name="subordinate"/> would close a loop.</summary>
    public static bool WouldCreateCycle(IEnumerable<(int Supervisor, int Subordinate)> edges, int supervisor, int subordinate)
    {
        return supervisor == subordinate || Subordinates(edges, subordinate).Contains(supervisor);
    }
}

/// <summary>
/// Data-level authorization for employees (the third tier of the PHP model). Rules:
/// permissions of all roles are OR-ed; the <c>self=0</c> rows always apply and the <c>self=1</c> rows are added when the target is the
/// actor's own employee; Admin sees every employee, Supervisor sees the whole chain of subordinates (direct and indirect), and anybody with an
/// employee record sees themselves when a role grants read on the data group with <c>self=1</c>.
/// Not verified line by line against PHP (see docs/findings.md section 7).
/// </summary>
public sealed class EmployeeAccessService
{
    private readonly OhrmDbContext _db;
    private readonly PermissionService _permissions;

    public EmployeeAccessService(OhrmDbContext db, PermissionService permissions)
    {
        _db = db;
        _permissions = permissions;
    }

    public async Task<HashSet<int>> SubordinateChainAsync(int root, CancellationToken ct = default)
    {
        var result = new HashSet<int>();
        var frontier = new List<int> { root };
        while (frontier.Count > 0)
        {
            var current = frontier;
            var next = await _db.ReportTos.AsNoTracking().Where(r => current.Contains(r.ErepSupEmpNumber)).Select(r => r.ErepSubEmpNumber).Distinct().ToListAsync(ct);
            frontier = new List<int>();
            foreach (var n in next)
            {
                if (n != root && result.Add(n))
                {
                    frontier.Add(n);
                }
            }
        }
        return result;
    }

    public async Task<EmployeeScope> GetScopeAsync(Actor actor, string dataGroup, CancellationToken ct = default)
    {
        var all = false;
        var set = new HashSet<int>();
        var own = actor.OwnEmpNumber;

        if (own != null && (await _permissions.GetDataGroupPermissionsAsync(dataGroup, actor.Roles, true, ct)).CanRead)
        {
            set.Add(own.Value);
        }
        foreach (var role in actor.Roles)
        {
            var permission = await _permissions.GetDataGroupPermissionsAsync(dataGroup, new[] { role }, false, ct);
            if (!permission.CanRead)
            {
                continue;
            }
            if (role == RoleNames.Admin)
            {
                all = true;
            }
            else if (role == RoleNames.Supervisor && own != null)
            {
                set.UnionWith(await SubordinateChainAsync(own.Value, ct));
            }
        }
        return new EmployeeScope(all, set);
    }

    public async Task<ResourcePermission> GetPermissionAsync(Actor actor, string dataGroup, int targetEmpNumber, CancellationToken ct = default)
    {
        var permission = await _permissions.GetDataGroupPermissionsAsync(dataGroup, actor.Roles, false, ct);
        if (actor.IsSelf(targetEmpNumber))
        {
            permission = permission.OrWith(await _permissions.GetDataGroupPermissionsAsync(dataGroup, actor.Roles, true, ct));
        }
        return permission;
    }

    /// <summary>Throws 403 unless the target employee is in the actor's scope and the operation is permitted on the data group.</summary>
    public async Task RequireAsync(Actor actor, string dataGroup, int targetEmpNumber, Operation operation, CancellationToken ct = default)
    {
        var scope = await GetScopeAsync(actor, dataGroup, ct);
        if (!scope.Contains(targetEmpNumber))
        {
            throw new ForbiddenApiException();
        }
        if (scope.All && !await _db.Employees.AnyAsync(e => e.EmpNumber == targetEmpNumber && e.PurgedAt == null, ct))
        {
            throw new NotFoundApiException();
        }
        var permission = await GetPermissionAsync(actor, dataGroup, targetEmpNumber, ct);
        var allowed = operation switch
        {
            Operation.Read => permission.CanRead,
            Operation.Create => permission.CanCreate,
            Operation.Update => permission.CanUpdate,
            _ => permission.CanDelete,
        };
        if (!allowed)
        {
            throw new ForbiddenApiException();
        }
    }
}
