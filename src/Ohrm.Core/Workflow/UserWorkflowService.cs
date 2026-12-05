using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Authorization;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Workflow;

/// <summary>Pure rules of the user-role side of the state machine, separate so they can be tested without a database.</summary>
public static class WorkflowRules
{
    /// <summary>
    /// fixUserRoleNameForWorkflowStateMachine: the seed stores the ESS role as "ESS User" in every workflow except leave, and the hiring manager
    /// as "HIRING MANAGER" in the recruitment workflow.
    /// </summary>
    public static string StateMachineRoleName(string role, string workflow)
    {
        if (role == RoleNames.Ess && workflow != Flows.Leave)
        {
            return "ESS User";
        }
        if (role == RoleNames.HiringManager && workflow == Flows.Recruitment)
        {
            return "HIRING MANAGER";
        }
        return role;
    }

    /// <summary>
    /// BasicUserRoleManager::filterRoles. Excluded roles are dropped, then only the included ones are kept (when given). With an employee
    /// entity, the Supervisor role only applies when that employee is a direct subordinate of the user and the ESS role only when it is the
    /// user's own record.
    /// </summary>
    public static List<string> FilterRoles(
        IEnumerable<string> roles, IReadOnlyCollection<string> exclude, IReadOnlyCollection<string> include,
        int? ownEmpNumber, int? entityEmpNumber, Func<int, bool> isSupervisorFor)
    {
        var result = roles.ToList();
        if (exclude.Count > 0)
        {
            result = result.Where(r => !exclude.Contains(r)).ToList();
        }
        if (include.Count > 0)
        {
            result = result.Where(include.Contains).ToList();
        }
        if (entityEmpNumber != null)
        {
            result = result.Where(role =>
                role == RoleNames.Supervisor ? isSupervisorFor(entityEmpNumber.Value)
                : role == RoleNames.Ess ? ownEmpNumber == entityEmpNumber
                : true).ToList();
        }
        return result;
    }

    /// <summary>getUniqueActionsBasedOnPriority: one item per action; a later item replaces the current one only with a strictly higher priority.</summary>
    public static Dictionary<string, WorkflowStateMachine> MergeByPriority(Dictionary<string, WorkflowStateMachine> current, IEnumerable<WorkflowStateMachine> items)
    {
        foreach (var item in items)
        {
            if (!current.TryGetValue(item.Action, out var existing) || item.Priority > existing.Priority)
            {
                current[item.Action] = item;
            }
        }
        return current;
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// The user-role side of the state machine, a port of BasicUserRoleManager::isActionAllowed / getAllowedActions / getActionableStates:
// the answer is the union over the roles of the user (after filtering), each looked up under its state machine role name.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class UserWorkflowService
{
    private static readonly IReadOnlyCollection<string> None = Array.Empty<string>();

    private readonly OhrmDbContext _db;
    private readonly WorkflowStateMachineService _machine;

    public UserWorkflowService(OhrmDbContext db, WorkflowStateMachineService machine)
    {
        _db = db;
        _machine = machine;
    }

    private async Task<List<string>> FilteredRolesAsync(Actor actor, IReadOnlyCollection<string>? exclude, IReadOnlyCollection<string>? include, int? entityEmpNumber, CancellationToken ct)
    {
        HashSet<int>? subordinates = null;
        if (entityEmpNumber != null && actor.Roles.Contains(RoleNames.Supervisor) && actor.OwnEmpNumber != null)
        {
            var own = actor.OwnEmpNumber.Value;
            subordinates = (await _db.ReportTos.AsNoTracking().Where(r => r.ErepSupEmpNumber == own).Select(r => r.ErepSubEmpNumber).ToListAsync(ct)).ToHashSet();
        }
        return WorkflowRules.FilterRoles(actor.Roles, exclude ?? None, include ?? None, actor.OwnEmpNumber, entityEmpNumber, n => subordinates != null && subordinates.Contains(n));
    }

    /// <summary>True when any (filtered) role of the user may do <paramref name="action"/> in <paramref name="state"/> of the workflow.</summary>
    public async Task<bool> IsActionAllowedAsync(
        Actor actor, string workflow, string state, string action,
        IReadOnlyCollection<string>? rolesToExclude = null, IReadOnlyCollection<string>? rolesToInclude = null, int? employeeEntity = null, CancellationToken ct = default)
    {
        foreach (var role in await FilteredRolesAsync(actor, rolesToExclude, rolesToInclude, employeeEntity, ct))
        {
            if (await _machine.IsActionAllowedAsync(workflow, state, WorkflowRules.StateMachineRoleName(role, workflow), action, ct))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The workflow items the user may use in the state, one per action (the highest priority wins), keyed by action.</summary>
    public async Task<IReadOnlyDictionary<string, WorkflowStateMachine>> GetAllowedActionsAsync(
        Actor actor, string workflow, string state,
        IReadOnlyCollection<string>? rolesToExclude = null, IReadOnlyCollection<string>? rolesToInclude = null, int? employeeEntity = null, CancellationToken ct = default)
    {
        var all = new Dictionary<string, WorkflowStateMachine>();
        foreach (var role in await FilteredRolesAsync(actor, rolesToExclude, rolesToInclude, employeeEntity, ct))
        {
            var items = await _machine.GetAllowedWorkflowItemsAsync(workflow, state, WorkflowRules.StateMachineRoleName(role, workflow), ct);
            if (items.Count > 0)
            {
                WorkflowRules.MergeByPriority(all, items);
            }
        }
        return all;
    }

    /// <summary>The distinct states in which the user can do at least one of the actions.</summary>
    public async Task<IReadOnlyList<string>> GetActionableStatesAsync(
        Actor actor, string workflow, IReadOnlyCollection<string> actions,
        IReadOnlyCollection<string>? rolesToExclude = null, IReadOnlyCollection<string>? rolesToInclude = null, int? employeeEntity = null, CancellationToken ct = default)
    {
        var states = new List<string>();
        foreach (var role in await FilteredRolesAsync(actor, rolesToExclude, rolesToInclude, employeeEntity, ct))
        {
            var found = await _machine.GetActionableStatesAsync(workflow, WorkflowRules.StateMachineRoleName(role, workflow), actions, ct);
            if (found != null)
            {
                states = states.Union(found).ToList();
            }
        }
        return states;
    }
}
