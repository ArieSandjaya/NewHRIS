using System.Globalization;
using Ohrm.Core.Authorization;
using Ohrm.Core.Workflow;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

/// <summary>LeaveAllocationServiceException: a rule of applying or assigning leave failed; the message is shown to the user (a 400 in the API).</summary>
public sealed class LeaveAllocationException : Exception
{
    public LeaveAllocationException(string message) : base(message)
    {
    }

    public static LeaveAllocationException OverlappingLeavesFound() => new("Overlapping Leave Request Found");

    public static LeaveAllocationException WorkShiftLengthExceeded() => new("Work Shift Length Exceeded");

    public static LeaveAllocationException LeaveBalanceExceeded() => new("Leave Balance Exceeded");

    public static LeaveAllocationException LeaveQuotaWillExceed() => new("Leave Quota will Exceed");

    public static LeaveAllocationException NoWorkingDaysSelected() => new("Failed to Submit: No Working Days Selected");

    public static LeaveAllocationException CannotApplyBeyond(string endDate) => new("Cannot Apply Leave Beyond " + endDate);

    public static LeaveAllocationException CannotAssignBeyond(string endDate) => new("Cannot Assign Leave Beyond " + endDate);
}

public sealed record LeaveAllocationResult(LeaveRequest Request, IReadOnlyList<LeaveDay> Days);

// ------------------------------------------------------------------------------------------------------------------------
// Applying for leave (LeaveApplicationService) and assigning leave to an employee (LeaveAssignmentService), following OrangeHRM 5.9.1.
// Both: the end date may not pass the last day of the generated leave periods; no overlapping leave; the hours of a day may not pass the work
// shift; weekend and holiday days are saved with their own status and use no entitlement. They differ in the status of a working day (APPLY or
// ASSIGN item of the leave workflow in state INITIAL, default pending approval or approved) and in the balance: apply fails with "Leave Balance
// Exceeded" when the entitlements do not cover the days, assign never does. The leave request's "date applied" is the first day of the leave.
// The LeaveApply/LeaveAssign events (notification e-mails) are not sent here.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveAllocationService
{
    private const string InitialState = "INITIAL";

    private readonly OhrmDbContext _db;
    private readonly WorkScheduleService _schedules;
    private readonly LeaveRequestQueries _queries;
    private readonly LeavePeriodService _periods;
    private readonly LeaveConsumptionService _consumption;
    private readonly UserWorkflowService _workflow;
    private readonly TimeProvider _clock;

    public LeaveAllocationService(
        OhrmDbContext db, WorkScheduleService schedules, LeaveRequestQueries queries, LeavePeriodService periods,
        LeaveConsumptionService consumption, UserWorkflowService workflow, TimeProvider? clock = null)
    {
        _db = db;
        _schedules = schedules;
        _queries = queries;
        _periods = periods;
        _consumption = consumption;
        _workflow = workflow;
        _clock = clock ?? TimeProvider.System;
    }

    public Task<LeaveAllocationResult> ApplyAsync(Actor actor, LeaveParameter p, CancellationToken ct = default) => RunAsync(actor, p, apply: true, ct);

    public Task<LeaveAllocationResult> AssignAsync(Actor actor, LeaveParameter p, CancellationToken ct = default) => RunAsync(actor, p, apply: false, ct);

    private async Task<LeaveAllocationResult> RunAsync(Actor actor, LeaveParameter p, bool apply, CancellationToken ct)
    {
        var maxEnd = await _periods.GetMaxAllowedLeavePeriodEndDateAsync(ct);
        if (maxEnd != null && p.ToDate > maxEnd)
        {
            var text = maxEnd.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            throw apply ? LeaveAllocationException.CannotApplyBeyond(text) : LeaveAllocationException.CannotAssignBeyond(text);
        }

        var schedule = await _schedules.GetAsync(p.EmpNumber, p.FromDate, p.ToDate, ct);
        if (await HasOverlapAsync(p, schedule, ct))
        {
            throw LeaveAllocationException.OverlappingLeavesFound();
        }
        if (await IsWorkShiftLengthExceededAsync(p, schedule, ct))
        {
            throw LeaveAllocationException.WorkShiftLengthExceeded();
        }

        var workflowStatus = await WorkflowStatusAsync(actor, p, apply, ct);
        var days = LeaveAllocationRules.CreateLeaveDays(p, schedule, (isWeekend, isHoliday, _) => LeaveAllocationRules.StatusOf(apply, isWeekend, isHoliday, workflowStatus));

        var holidayStatuses = new[] { LeaveStatuses.Weekend, LeaveStatuses.Holiday };
        var workingDays = days.Where(d => !holidayStatuses.Contains(d.Status)).ToList();
        CurrentAndChange? entitlements = null;
        if (workingDays.Count > 0)
        {
            var empNumber = apply ? actor.OwnEmpNumber ?? throw new InvalidOperationException("The user has no employee record.") : p.EmpNumber;
            entitlements = await _consumption.HandleLeaveCreateAsync(empNumber, p.LeaveTypeId, workingDays, allowNoEntitlements: !apply, ct);
            if (apply && entitlements == null)
            {
                throw LeaveAllocationException.LeaveBalanceExceeded();
            }
        }
        if (workingDays.Count == 0)
        {
            throw LeaveAllocationException.NoWorkingDaysSelected();
        }

        try
        {
            var request = new LeaveRequest { LeaveTypeId = (uint)p.LeaveTypeId, DateApplied = p.FromDate, EmpNumber = p.EmpNumber };
            await _consumption.SaveLeaveRequestAsync(request, days, entitlements ?? new CurrentAndChange(), ct);
            if (!string.IsNullOrEmpty(p.Comment))
            {
                _db.LeaveRequestComments.Add(new LeaveRequestComment
                {
                    LeaveRequestId = request.Id, CreatedById = actor.User.UserId, CreatedByEmpNumber = actor.OwnEmpNumber,
                    Comment = p.Comment, CreatedAt = _clock.GetUtcNow().UtcDateTime,
                });
                await _db.SaveChangesAsync(ct);
            }
            return new LeaveAllocationResult(request, days);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            throw LeaveAllocationException.LeaveQuotaWillExceed();
        }
    }

    /// <summary>The status given by the APPLY / ASSIGN workflow item (state INITIAL) of the user for the employee, else pending approval / approved.</summary>
    private async Task<int> WorkflowStatusAsync(Actor actor, LeaveParameter p, bool apply, CancellationToken ct)
    {
        var items = await _workflow.GetAllowedActionsAsync(actor, Flows.Leave, InitialState, employeeEntity: p.EmpNumber, ct: ct);
        var action = apply ? "APPLY" : "ASSIGN";
        var fallback = apply ? LeaveStatuses.PendingApproval : LeaveStatuses.Approved;
        return items.TryGetValue(action, out var item) ? await _queries.GetLeaveStatusByNameAsync(item.ResultingState, ct) : fallback;
    }

    private async Task<bool> HasOverlapAsync(LeaveParameter p, IWorkSchedule schedule, CancellationToken ct)
    {
        var w = LeaveAllocationRules.OverlapWindows(p, schedule);
        var overlapping = await _queries.GetOverlappingLeaveAsync(p.FromDate, p.ToDate, p.EmpNumber, w.StartDayStart, w.StartDayEnd, w.AllPartialDays, w.EndDayStart, w.EndDayEnd, ct);
        return overlapping.Count > 0;
    }

    private async Task<bool> IsWorkShiftLengthExceededAsync(LeaveParameter p, IWorkSchedule schedule, CancellationToken ct)
    {
        var existing = new Dictionary<DateTime, double>();
        foreach (var date in LeaveAllocationRules.DateRange(p.FromDate, p.ToDate))
        {
            existing[date] = await _queries.GetTotalLeaveDurationAsync(p.EmpNumber, date, ct) ?? 0;
        }
        return LeaveAllocationRules.WorkShiftExceededDates(p, schedule, d => existing[d.Date]).Count > 0;
    }
}
