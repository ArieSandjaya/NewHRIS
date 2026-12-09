using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Core.Pim;
using Ohrm.Core.Workflow;
using Ohrm.Domain;
using Ohrm.Domain.Entities;
using LeaveRow = Ohrm.Domain.Entities.Leave;

namespace Ohrm.Core.Leave;

public sealed record LeaveStatusLength(int Id, string Name, double LengthDays);

public sealed record LeaveDurationTypeView(int? Id, string? Type);

public sealed record LeaveDatesView(string FromDate, string? ToDate, LeaveDurationTypeView DurationType, string? StartTime, string? EndTime);

public sealed record AllowedActionView(string Action, string Name);

public sealed record LeaveBalanceView(double Entitled, double Used, double Scheduled, double Pending, double Taken, double Balance, string AsAtDate, string? EndDate);

public sealed record LeaveBalanceWithPeriodView(LeavePeriodView Period, LeaveBalanceView Balance);

public sealed record LeaveRequestEmployeeView(int EmpNumber, string LastName, string FirstName, string? MiddleName, string? EmployeeId, int? TerminationId);

public sealed record LastCommentView(int Id, string? Comment, string Date, string Time);

/// <summary>LeaveRequestModel (model=default).</summary>
public sealed record LeaveRequestView(int Id, EntitlementLeaveType LeaveType, string DateApplied);

/// <summary>LeaveRequestDetailedModel (model=detailed).</summary>
public sealed record LeaveRequestDetailedView(
    int Id, LeaveDatesView Dates, double NoOfDays, IReadOnlyList<LeaveBalanceWithPeriodView> LeaveBalances, bool MultiPeriod,
    IReadOnlyList<LeaveStatusLength> LeaveBreakdown, IReadOnlyList<AllowedActionView> AllowedActions, bool HasMultipleStatus,
    LeaveRequestEmployeeView Employee, EntitlementLeaveType LeaveType, LastCommentView? LastComment);

public sealed record LeaveRequestSearch(
    int? EmpNumber, IReadOnlyList<int>? EmpNumbers, DateTime? FromDate, DateTime? ToDate, IReadOnlyList<int>? Statuses, int? SubunitId, int? LeaveTypeId, string? IncludeEmployees);

/// <summary>Pure rules used to describe a leave request (DetailedLeaveRequest).</summary>
public static class LeaveRequestRules
{
    /// <summary>The names used in the breakdown and as the workflow state: the status name in "Title Case" (LeaveDecorator::getLeaveStatus).</summary>
    public static string TitleCase(string name)
    {
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.ToLowerInvariant());
    }

    /// <summary>The allowed action as shown: "APPROVE" becomes "Approve" (ucwords(strtolower)).</summary>
    public static string ActionName(string action) => TitleCase(action);

    /// <summary>getLeaveBreakdown: lengths per status in order of first appearance; weekend and holiday days are left out.</summary>
    public static List<(int Status, double LengthDays)> Breakdown(IEnumerable<(int Status, double LengthDays)> leaves)
    {
        var result = new List<(int Status, double LengthDays)>();
        foreach (var (status, length) in leaves)
        {
            if (status == LeaveStatuses.Weekend || status == LeaveStatuses.Holiday)
            {
                continue;
            }
            var index = result.FindIndex(r => r.Status == status);
            if (index >= 0)
            {
                result[index] = (status, result[index].LengthDays + length);
            }
            else
            {
                result.Add((status, length));
            }
        }
        return result;
    }

    /// <summary>generateLeaveStatusByLeaveType: the workflow state of a request whose leave type was deleted gets a prefix.</summary>
    public static string WorkflowState(string statusName, bool leaveTypeDeleted)
    {
        return leaveTypeDeleted ? "LEAVE TYPE DELETED " + statusName : statusName;
    }

    /// <summary>
    /// generateIncludeRolesForLeaveWorkflowByEmployee: on one's own request only the ESS role counts (the original always gives ESS the right to
    /// its own workflow); otherwise all roles count.
    /// </summary>
    public static IReadOnlyCollection<string> IncludeRoles(int employeeNumber, int? loggedInEmpNumber)
    {
        return loggedInEmpNumber == employeeNumber ? new[] { RoleNames.Ess } : Array.Empty<string>();
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Leave requests, following OrangeHRM 5.9.1 EmployeeLeaveRequestAPI, MyLeaveRequestAPI, LeaveRequestService and DetailedLeaveRequest.
// List: the leave days are filtered first (dates, statuses), then grouped by request; requests are ordered by their first matching leave
// date (default newest first), then by employee last and first name. A request with several statuses has no allowed actions; an action must be
// one of the workflow items the user may use for the request's single status, and then every leave day moves to the item's resulting state
// (cancelled or rejected days give their entitlement back). The leave request events (e-mails) are not sent here.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveRequestService
{
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "leave.date" };
    public static readonly int[] AllStatuses = { LeaveStatuses.Rejected, LeaveStatuses.Cancelled, LeaveStatuses.PendingApproval, LeaveStatuses.Approved, LeaveStatuses.Taken };

    private readonly OhrmDbContext _db;
    private readonly LeaveRequestQueries _queries;
    private readonly LeaveConsumptionService _consumption;
    private readonly LeaveEntitlementService _entitlements;
    private readonly LeavePeriodService _periods;
    private readonly UserWorkflowService _workflow;
    private readonly EmployeeAccessService _access;
    private Dictionary<int, string>? _statusNames;

    public LeaveRequestService(
        OhrmDbContext db, LeaveRequestQueries queries, LeaveConsumptionService consumption, LeaveEntitlementService entitlements,
        LeavePeriodService periods, UserWorkflowService workflow, EmployeeAccessService access)
    {
        _db = db;
        _queries = queries;
        _consumption = consumption;
        _entitlements = entitlements;
        _periods = periods;
        _workflow = workflow;
        _access = access;
    }

    private static string Ymd(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task<Dictionary<int, string>> StatusNamesAsync(CancellationToken ct)
    {
        return _statusNames ??= await _db.LeaveStatuses.AsNoTracking().ToDictionaryAsync(s => (int)s.Status, s => s.Name, ct);
    }

    // ---- search --------------------------------------------------------------------------------------------------------

    private sealed class RequestRow
    {
        public LeaveRequest Request { get; init; } = null!;

        public DateTime? MinDate { get; init; }
    }

    private async Task<IQueryable<RequestRow>> BuildAsync(LeaveRequestSearch s, CancellationToken ct)
    {
        await _queries.MarkApprovedLeaveAsTakenAsync(ct);
        IQueryable<LeaveRow> leaves = _db.Leaves.AsNoTracking();
        if (s.FromDate != null)
        {
            var from = s.FromDate.Value;
            leaves = leaves.Where(l => l.Date >= from);
        }
        if (s.ToDate != null)
        {
            var to = s.ToDate.Value;
            leaves = leaves.Where(l => l.Date <= to);
        }
        if (s.Statuses != null)
        {
            var statuses = s.Statuses.Select(i => (short?)i).ToList();
            leaves = leaves.Where(l => statuses.Contains(l.Status));
        }
        var grouped = leaves.GroupBy(l => l.LeaveRequestId).Select(g => new { RequestId = g.Key, MinDate = g.Min(l => l.Date) });

        var requests = _db.LeaveRequests.AsNoTracking().Where(r => r.Employee.PurgedAt == null);
        if (s.EmpNumber != null)
        {
            var emp = s.EmpNumber.Value;
            requests = requests.Where(r => r.EmpNumber == emp);
        }
        else if (s.EmpNumbers != null)
        {
            var numbers = s.EmpNumbers.ToList();
            requests = requests.Where(r => numbers.Contains(r.EmpNumber));
        }
        if (s.LeaveTypeId != null)
        {
            var type = (uint)s.LeaveTypeId.Value;
            requests = requests.Where(r => r.LeaveTypeId == type);
        }
        if (s.SubunitId != null)
        {
            var root = await _db.Subunits.AsNoTracking().FirstOrDefaultAsync(x => x.Id == s.SubunitId, ct);
            if (root?.Lft == null || root.Rgt == null)
            {
                requests = requests.Where(r => false);
            }
            else
            {
                var lft = root.Lft;
                var rgt = root.Rgt;
                var chain = _db.Subunits.Where(x => x.Lft >= lft && x.Rgt <= rgt).Select(x => (int?)x.Id);
                requests = requests.Where(r => chain.Contains(r.Employee.WorkStation));
            }
        }
        var mode = s.IncludeEmployees ?? "onlyCurrent";
        if (mode == "onlyCurrent")
        {
            requests = requests.Where(r => r.Employee.TerminationId == null);
        }
        else if (mode == "onlyPast")
        {
            requests = requests.Where(r => r.Employee.TerminationId != null);
        }

        return from g in grouped join r in requests on g.RequestId equals r.Id select new RequestRow { Request = r, MinDate = g.MinDate };
    }

    public async Task<PagedResult<LeaveRequestDetailedView>> SearchAsync(Actor actor, LeaveRequestSearch s, ListQuery q, CancellationToken ct = default)
    {
        var query = await BuildAsync(s, ct);
        var total = await query.CountAsync(ct);
        var ordered = q.Descending ? query.OrderByDescending(x => x.MinDate) : query.OrderBy(x => x.MinDate);
        var page = ordered.ThenBy(x => x.Request.Employee.LastName).ThenBy(x => x.Request.Employee.FirstName).ThenBy(x => x.Request.Id).Skip(q.Offset);
        if (!q.Unlimited)
        {
            page = page.Take(q.Limit);
        }
        var ids = (await page.Select(x => x.Request.Id).ToListAsync(ct));
        var views = new List<LeaveRequestDetailedView>();
        foreach (var id in ids)
        {
            views.Add(await GetDetailedAsync(actor, (int)id, ct));
        }
        return new PagedResult<LeaveRequestDetailedView>(views, total);
    }

    // ---- one request ---------------------------------------------------------------------------------------------------

    public Task<LeaveRequest?> GetRequestAsync(int id, CancellationToken ct = default)
    {
        return _db.LeaveRequests.Include(r => r.LeaveType).Include(r => r.Employee).FirstOrDefaultAsync(r => r.Id == (uint)id, ct);
    }

    public static LeaveRequestView ToView(LeaveRequest r)
    {
        return new LeaveRequestView((int)r.Id, new EntitlementLeaveType((int)r.LeaveType.Id, r.LeaveType.Name, r.LeaveType.Deleted), Ymd(r.DateApplied));
    }

    private async Task<List<LeaveRow>> LeavesOfAsync(uint requestId, CancellationToken ct)
    {
        return await _db.Leaves.AsNoTracking().Where(l => l.LeaveRequestId == requestId).OrderBy(l => l.Date).ThenBy(l => l.Id).ToListAsync(ct);
    }

    /// <summary>The request's own state: its leave days, the breakdown by status and what the user may do with it.</summary>
    public async Task<LeaveRequestDetailedView> GetDetailedAsync(Actor actor, int id, CancellationToken ct = default)
    {
        var request = await GetRequestAsync(id, ct) ?? throw new NotFoundApiException();
        var leaves = await LeavesOfAsync(request.Id, ct);
        if (leaves.Count == 0)
        {
            throw new InvalidOperationException("Not excepting empty iterable");
        }
        var names = await StatusNamesAsync(ct);
        var breakdown = LeaveRequestRules.Breakdown(leaves.Select(l => ((int)(l.Status ?? 0), (double)(l.LengthDays ?? 0m))))
            .Select(b => new LeaveStatusLength(b.Status, LeaveRequestRules.TitleCase(names[b.Status]), b.LengthDays)).ToList();
        var hasMultiple = breakdown.Count > 1;

        var allowed = new List<AllowedActionView>();
        if (!hasMultiple && breakdown.Count == 1)
        {
            foreach (var item in await AllowedWorkflowsAsync(actor, request, breakdown[0].Name, ct))
            {
                allowed.Add(new AllowedActionView(item.Action, LeaveRequestRules.ActionName(item.Action)));
            }
        }
        var balances = await BalancesAsync(request, leaves, ct);
        var last = await _db.LeaveRequestComments.AsNoTracking().Where(c => c.LeaveRequestId == request.Id).OrderByDescending(c => c.CreatedAt).FirstOrDefaultAsync(ct);
        var e = request.Employee;
        return new LeaveRequestDetailedView(
            (int)request.Id, DatesOf(leaves), leaves.Sum(l => (double)(l.LengthDays ?? 0m)), balances, balances.Count > 1, breakdown, allowed, hasMultiple,
            new LeaveRequestEmployeeView(e.EmpNumber, e.LastName, e.FirstName, e.MiddleName, e.EmployeeId, e.TerminationId),
            new EntitlementLeaveType((int)request.LeaveType.Id, request.LeaveType.Name, request.LeaveType.Deleted),
            last == null ? null : new LastCommentView(last.Id, last.Comment, Ymd(last.CreatedAt ?? default), (last.CreatedAt ?? default).ToString("HH:mm", CultureInfo.InvariantCulture)));
    }

    private static LeaveDatesView DatesOf(IReadOnlyList<LeaveRow> leaves)
    {
        var first = leaves[0].Date ?? default;
        if (leaves.Count == 1)
        {
            var leave = leaves[0];
            LeaveDuration.DurationMap.TryGetValue(leave.DurationType, out var type);
            var full = type == LeaveDuration.FullDay;
            return new LeaveDatesView(Ymd(first), null, new LeaveDurationTypeView(leave.DurationType, type),
                full ? null : FormatTime(leave.StartTime), full ? null : FormatTime(leave.EndTime));
        }
        return new LeaveDatesView(Ymd(first), Ymd(leaves[^1].Date ?? default), new LeaveDurationTypeView(null, null), null, null);
    }

    private static string? FormatTime(TimeSpan? t) => t == null ? null : t.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture);

    private async Task<List<LeaveBalanceWithPeriodView>> BalancesAsync(LeaveRequest request, IReadOnlyList<LeaveRow> leaves, CancellationToken ct)
    {
        var seen = new Dictionary<string, (LeavePeriod Period, LeaveRow First)>();
        foreach (var leave in leaves)
        {
            var period = await _periods.GetCurrentLeavePeriodByDateAsync(leave.Date ?? default, ct);
            if (period == null)
            {
                continue;
            }
            var key = period.YmdStartDate + "_" + period.YmdEndDate;
            seen.TryAdd(key, (period, leave));
        }
        var result = new List<LeaveBalanceWithPeriodView>();
        foreach (var (period, first) in seen.Values)
        {
            var b = await _entitlements.GetLeaveBalanceAsync(request.EmpNumber, (int)request.LeaveTypeId, first.Date, period.EndDate, ct);
            result.Add(new LeaveBalanceWithPeriodView(
                new LeavePeriodView(period.YmdStartDate, period.YmdEndDate),
                new LeaveBalanceView((double)b.Entitled, (double)b.Used, (double)b.Scheduled, (double)b.Pending, (double)b.Taken, (double)b.Balance, b.YmdAsAtDate, b.YmdEndDate)));
        }
        return result;
    }

    // ---- workflow ------------------------------------------------------------------------------------------------------

    private Task<List<WorkflowStateMachine>> AllowedWorkflowsAsync(Actor actor, LeaveRequest request, string statusName, CancellationToken ct)
        => GetAllowedWorkflowsAsync(actor, request.EmpNumber, request.LeaveType.Deleted, statusName, ct);

    /// <summary>getLeaveRequestAllowedWorkflows: the workflow items of the leave workflow the user may use for the employee, leave type and status.</summary>
    public async Task<List<WorkflowStateMachine>> GetAllowedWorkflowsAsync(Actor actor, int empNumber, bool leaveTypeDeleted, string statusName, CancellationToken ct = default)
    {
        var state = LeaveRequestRules.WorkflowState(statusName, leaveTypeDeleted);
        var include = LeaveRequestRules.IncludeRoles(empNumber, actor.OwnEmpNumber);
        var items = await _workflow.GetAllowedActionsAsync(actor, Flows.Leave, state, null, include, empNumber, ct);
        return items.Values.ToList();
    }

    public async Task<IReadOnlyDictionary<int, string>> GetStatusNamesAsync(CancellationToken ct = default) => await StatusNamesAsync(ct);

    /// <summary>The balance of the leave period that holds the date, as asked from the first leave of the request.</summary>
    public async Task<LeaveBalanceWithPeriodView> BalanceForLeaveAsync(int empNumber, int leaveTypeId, DateTime leaveDate, DateTime firstLeaveOfRequest, CancellationToken ct = default)
    {
        var period = await _periods.GetCurrentLeavePeriodByDateAsync(leaveDate, ct) ?? throw new BadRequestApiException("Leave Period Start Date Is Not Defined.");
        var b = await _entitlements.GetLeaveBalanceAsync(empNumber, leaveTypeId, firstLeaveOfRequest, period.EndDate, ct);
        return new LeaveBalanceWithPeriodView(
            new LeavePeriodView(period.YmdStartDate, period.YmdEndDate),
            new LeaveBalanceView((double)b.Entitled, (double)b.Used, (double)b.Scheduled, (double)b.Pending, (double)b.Taken, (double)b.Balance, b.YmdAsAtDate, b.YmdEndDate));
    }

    /// <summary>
    /// PUT of a leave request (update): the request must be accessible (403), have a single status (400), and the action must be allowed (400);
    /// then every leave day takes the resulting state of the workflow item.
    /// </summary>
    public async Task ChangeStatusAsync(Actor actor, LeaveRequest request, string action, CancellationToken ct = default, string multipleStatusMessage = "Leave request has multiple statuses")
    {
        var leaves = await _db.Leaves.AsNoTracking().Where(l => l.LeaveRequestId == request.Id).OrderBy(l => l.Date).ToListAsync(ct);
        var names = await StatusNamesAsync(ct);
        var breakdown = LeaveRequestRules.Breakdown(leaves.Select(l => ((int)(l.Status ?? 0), (double)(l.LengthDays ?? 0m)))).ToList();
        if (breakdown.Count > 1)
        {
            throw new BadRequestApiException(multipleStatusMessage);
        }
        var statusName = breakdown.Count == 1 ? LeaveRequestRules.TitleCase(names[breakdown[0].Status]) : null;
        var workflow = statusName == null ? null : (await AllowedWorkflowsAsync(actor, request, statusName, ct)).FirstOrDefault(w => w.Action == action);
        if (workflow == null)
        {
            throw new BadRequestApiException("Performed action not allowed");
        }
        await ChangeLeavesStatusAsync(leaves.Select(l => l.Id).ToList(), workflow, ct);
    }

    /// <summary>_changeLeaveStatus: weekend and holiday days are left alone; cancelled or rejected days give their entitlements back.</summary>
    public async Task ChangeLeavesStatusAsync(IReadOnlyList<int> leaveIds, WorkflowStateMachine workflow, CancellationToken ct = default)
    {
        var newState = await _queries.GetLeaveStatusByNameAsync(workflow.ResultingState, ct);
        foreach (var id in leaveIds)
        {
            var leave = await _db.Leaves.AsNoTracking().FirstAsync(l => l.Id == id, ct);
            if (leave.Status == LeaveStatuses.Weekend || leave.Status == LeaveStatuses.Holiday)
            {
                continue;
            }
            CurrentAndChange? changes = null;
            var remove = newState == LeaveStatuses.Cancelled || newState == LeaveStatuses.Rejected;
            if (remove)
            {
                changes = await _consumption.HandleLeaveCancelAsync(leave, ct);
            }
            var tracked = await _db.Leaves.FirstAsync(l => l.Id == id, ct);
            tracked.Status = (short)newState;
            await _consumption.ChangeLeaveStatusAsync(tracked, changes, remove, ct);
        }
    }

    /// <summary>checkLeaveRequestAccessible of EmployeeLeaveRequestAPI: the employee must be accessible or the user's own.</summary>
    public async Task CheckAccessibleAsync(Actor actor, LeaveRequest request, bool selfOnly, CancellationToken ct = default)
    {
        var allowed = selfOnly ? actor.IsSelf(request.EmpNumber) : await _access.IsAccessibleAsync(actor, request.EmpNumber, ct);
        if (!allowed)
        {
            throw new ForbiddenApiException();
        }
    }
}
