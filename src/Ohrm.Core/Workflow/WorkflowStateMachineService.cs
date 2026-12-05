using Microsoft.EntityFrameworkCore;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Workflow;

/// <summary>The workflows of ohrm_workflow_state_machine (WorkflowStateMachine::FLOW_*). The table stores them as text.</summary>
public static class Flows
{
    public const string TimeTimesheet = "0";
    public const string Attendance = "1";
    public const string Recruitment = "2";
    public const string Employee = "3";
    public const string Leave = "4";
    public const string Review = "5";
    public const string SelfReview = "6";
    public const string Claim = "7";
}

/// <summary>The action codes of every workflow (WorkflowStateMachine::*_ACTION_*); the table stores them as text.</summary>
public static class FlowActions
{
    public static class Timesheet
    {
        public const string View = "0";
        public const string Submit = "1";
        public const string Approve = "2";
        public const string Reject = "3";
        public const string Reset = "4";
        public const string Modify = "5";
        public const string Create = "7";
    }

    public static class Attendance
    {
        public const string PunchIn = "0";
        public const string PunchOut = "1";
        public const string EditPunchInTime = "2";
        public const string EditPunchOutTime = "3";
        public const string Create = "4";
        public const string ProxyPunchIn = "5";
        public const string ProxyPunchOut = "6";
        public const string Delete = "7";
        public const string EditPunchTime = "8";
    }

    public static class Recruitment
    {
        public const string AttachVacancy = "1";
        public const string Shortlist = "2";
        public const string Reject = "3";
        public const string ScheduleInterview = "4";
        public const string MarkInterviewPassed = "5";
        public const string MarkInterviewFailed = "6";
        public const string OfferJob = "7";
        public const string DeclineOffer = "8";
        public const string Hire = "9";
        public const string ScheduleSecondInterview = "10";
    }

    public static class Employee
    {
        public const string Add = "1";
        public const string DeleteActive = "2";
        public const string Terminate = "3";
        public const string Reactivate = "4";
        public const string DeleteTerminated = "5";
    }

    public static class Review
    {
        public const string InactiveSave = "1";
        public const string Activate = "2";
        public const string InProgressSave = "3";
        public const string Complete = "4";
    }

    public static class Claim
    {
        public const string Submit = "1";
        public const string Approve = "2";
        public const string Pay = "3";
        public const string Cancel = "4";
        public const string Reject = "5";
    }

    public static class SelfReview
    {
        public const string SelfSave = "1";
        public const string SelfComplete = "2";
        public const string SupervisorAction = "3";
    }
}

/// <summary>Employee states in the employee workflow (Employee::STATE_*).</summary>
public static class EmployeeStates
{
    public const string Active = "ACTIVE";
    public const string Terminated = "TERMINATED";
    public const string NotExist = "NOT_EXIST";

    /// <summary>EmployeeDecorator::getState: terminated when the employee has a termination record.</summary>
    public static string Of(int? terminationId) => terminationId == null ? Active : Terminated;
}

// ------------------------------------------------------------------------------------------------------------------------
// The generic state machine, a port of OrangeHRM 5.9.1 AccessFlowStateMachineService and AccessFlowStateMachineDao. A row of
// ohrm_workflow_state_machine says: in <workflow> a user with <role> may do <action> on something in <state>, and it then moves to
// <resulting_state>. Role names are compared as the database compares them (case-insensitively, utf8mb4_unicode_ci), e.g. the
// seed stores ADMIN while the user role is Admin. The lists of allowed work-flow items are cached for the lifetime of the service
// (one request), like the static cache of the original; call ResetCache after changing records.
// The "allowed candidate/project/vacancy list" helpers of the original are marked TODO there and live in the later modules.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class WorkflowStateMachineService
{
    private readonly OhrmDbContext _db;
    private readonly Dictionary<string, IReadOnlyList<WorkflowStateMachine>> _allowedItemCache = new();

    public WorkflowStateMachineService(OhrmDbContext db)
    {
        _db = db;
    }

    private IQueryable<WorkflowStateMachine> Records() => _db.WorkflowStateMachines.AsNoTracking();

    /// <summary>The allowed actions of the role in the workflow (optionally only in <paramref name="state"/>); null when there are none.</summary>
    public async Task<IReadOnlyList<string>?> GetAllowedActionsAsync(string workflow, string? state, string role, CancellationToken ct = default)
    {
        var items = await QueryAllowedAsync(workflow, state, role, ct);
        return items.Count == 0 ? null : items.Select(i => i.Action).ToList();
    }

    /// <summary>The workflow rows of the role (optionally only in <paramref name="state"/>); cached per workflow, state and role.</summary>
    public async Task<IReadOnlyList<WorkflowStateMachine>> GetAllowedWorkflowItemsAsync(string workflow, string? state, string role, CancellationToken ct = default)
    {
        var key = workflow + "-" + state + "-" + role;
        if (!_allowedItemCache.TryGetValue(key, out var items))
        {
            items = await QueryAllowedAsync(workflow, state, role, ct);
            _allowedItemCache[key] = items;
        }
        return items;
    }

    private async Task<IReadOnlyList<WorkflowStateMachine>> QueryAllowedAsync(string workflow, string? state, string role, CancellationToken ct)
    {
        var query = Records().Where(w => w.Workflow == workflow && w.Role == role);
        if (!string.IsNullOrEmpty(state))
        {
            query = query.Where(w => w.State == state);
        }
        return await query.OrderBy(w => w.Id).ToListAsync(ct);
    }

    public Task<bool> IsActionAllowedAsync(string workflow, string state, string role, string action, CancellationToken ct = default)
    {
        return Records().AnyAsync(w => w.Workflow == workflow && w.State == state && w.Role == role && w.Action == action, ct);
    }

    /// <summary>The resulting state of the (first) matching row, or null when the action is not defined.</summary>
    public async Task<string?> GetNextStateAsync(string workflow, string state, string role, string action, CancellationToken ct = default)
    {
        var row = await Records().Where(w => w.Workflow == workflow && w.State == state && w.Role == role && w.Action == action).OrderBy(w => w.Id).FirstOrDefaultAsync(ct);
        return row?.ResultingState;
    }

    /// <summary>The states and the resulting states of every row of the role (states first, then resulting states, not de-duplicated); null when there are no rows.</summary>
    public async Task<IReadOnlyList<string>?> GetAllAllowedRecruitmentApplicationStatesAsync(string workflow, string role, CancellationToken ct = default)
    {
        var rows = await Records().Where(w => w.Workflow == workflow && w.Role == role).OrderBy(w => w.Id).ToListAsync(ct);
        return rows.Count == 0 ? null : rows.Select(r => r.State).Concat(rows.Select(r => r.ResultingState)).ToList();
    }

    /// <summary>The states in which the role can do at least one of the actions; null when there are none.</summary>
    public async Task<IReadOnlyList<string>?> GetActionableStatesAsync(string workflow, string role, IReadOnlyCollection<string> actions, CancellationToken ct = default)
    {
        var list = actions.ToList();
        var rows = await Records().Where(w => w.Workflow == workflow && w.Role == role && list.Contains(w.Action)).OrderBy(w => w.Id).ToListAsync(ct);
        return rows.Count == 0 ? null : rows.Select(r => r.State).ToList();
    }

    public async Task<IReadOnlyList<WorkflowStateMachine>> GetRecordsAsync(string workflow, string? role = null, CancellationToken ct = default)
    {
        var query = Records().Where(w => w.Workflow == workflow);
        if (!string.IsNullOrEmpty(role))
        {
            query = query.Where(w => w.Role == role);
        }
        return await query.OrderBy(w => w.Id).ToListAsync(ct);
    }

    public Task<WorkflowStateMachine?> GetWorkflowItemAsync(int id, CancellationToken ct = default)
    {
        return Records().FirstOrDefaultAsync(w => w.Id == id, ct);
    }

    public Task<WorkflowStateMachine?> GetWorkflowItemByStateActionAndRoleAsync(string workflow, string state, string action, string role, CancellationToken ct = default)
    {
        return Records().Where(w => w.Workflow == workflow && w.State == state && w.Role == role && w.Action == action).OrderBy(w => w.Id).FirstOrDefaultAsync(ct);
    }

    public async Task<WorkflowStateMachine> SaveRecordAsync(WorkflowStateMachine record, CancellationToken ct = default)
    {
        if (record.Id == 0)
        {
            _db.WorkflowStateMachines.Add(record);
        }
        else
        {
            _db.WorkflowStateMachines.Update(record);
        }
        await _db.SaveChangesAsync(ct);
        ResetCache();
        return record;
    }

    public async Task<IReadOnlyList<WorkflowStateMachine>> SaveRecordsAsync(IReadOnlyList<WorkflowStateMachine> records, CancellationToken ct = default)
    {
        foreach (var record in records)
        {
            if (record.Id == 0)
            {
                _db.WorkflowStateMachines.Add(record);
            }
            else
            {
                _db.WorkflowStateMachines.Update(record);
            }
        }
        await _db.SaveChangesAsync(ct);
        ResetCache();
        return records;
    }

    /// <summary>Deletes the rows matching all five values; true when something was deleted.</summary>
    public async Task<bool> DeleteRecordAsync(string workflow, string state, string role, string action, string resultingState, CancellationToken ct = default)
    {
        var rows = await _db.WorkflowStateMachines
            .Where(w => w.Workflow == workflow && w.State == state && w.Role == role && w.Action == action && w.ResultingState == resultingState)
            .ToListAsync(ct);
        _db.WorkflowStateMachines.RemoveRange(rows);
        await _db.SaveChangesAsync(ct);
        ResetCache();
        return rows.Count > 0;
    }

    /// <summary>Deletes every row of the role (in one workflow when given); returns the number of rows.</summary>
    public async Task<int> DeleteRecordsForUserRoleAsync(string? workflow, string role, CancellationToken ct = default)
    {
        var query = _db.WorkflowStateMachines.Where(w => w.Role == role);
        if (workflow != null)
        {
            query = query.Where(w => w.Workflow == workflow);
        }
        var rows = await query.ToListAsync(ct);
        _db.WorkflowStateMachines.RemoveRange(rows);
        await _db.SaveChangesAsync(ct);
        ResetCache();
        return rows.Count;
    }

    /// <summary>When a user role is renamed its workflow rows follow; returns the number of rows changed.</summary>
    public async Task<int> HandleUserRoleRenameAsync(string oldRoleName, string newRoleName, CancellationToken ct = default)
    {
        var rows = await _db.WorkflowStateMachines.Where(w => w.Role == oldRoleName).ToListAsync(ct);
        foreach (var row in rows)
        {
            row.Role = newRoleName;
        }
        await _db.SaveChangesAsync(ct);
        ResetCache();
        return rows.Count;
    }

    public void ResetCache() => _allowedItemCache.Clear();
}
