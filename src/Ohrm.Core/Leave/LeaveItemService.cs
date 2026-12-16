using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Core.Pim;
using Ohrm.Domain;
using Ohrm.Domain.Entities;
using LeaveRow = Ohrm.Domain.Entities.Leave;

namespace Ohrm.Core.Leave;

public sealed record LeaveStatusView(int Id, string Name);

/// <summary>LeaveModel.</summary>
public sealed record LeaveView(
    int Id, string Date, double LengthHours, double LengthDays, LeaveStatusView Status, LeaveRequestIdView LeaveRequest, EntitlementLeaveType LeaveType,
    string? StartTime, string? EndTime, LeaveDurationTypeView DurationType, LastCommentView? LastComment);

public sealed record LeaveRequestIdView(int Id);

/// <summary>EmployeeLeaveModel: the leave model without the last comment.</summary>
public sealed record EmployeeLeaveView(
    int Id, string Date, double LengthHours, double LengthDays, LeaveStatusView Status, LeaveRequestIdView LeaveRequest, EntitlementLeaveType LeaveType,
    string? StartTime, string? EndTime, LeaveDurationTypeView DurationType);

/// <summary>LeaveDetailedModel.</summary>
public sealed record LeaveDetailedView(
    int Id, LeaveDatesView Dates, double LengthHours, LeaveBalanceWithPeriodView LeaveBalance, LeaveStatusLength LeaveStatus,
    IReadOnlyList<AllowedActionView> AllowedActions, EntitlementLeaveType LeaveType, LastCommentView? LastComment);

public sealed record CommentView(int Id, int OwnerId, string Date, string Time, LeaveRequestEmployeeView? CreatedByEmployee, string? Comment);

public sealed record LeaveListResult(PagedResult<LeaveDetailedView> Page, LeaveRequestEmployeeView Employee, string StartDate, string EndDate);

public sealed record BulkAction(int Id, string? Action);

// ------------------------------------------------------------------------------------------------------------------------
// Single leave days and comments, following OrangeHRM 5.9.1 LeaveAPI, BulkLeaveAPI, EmployeeBulkLeaveRequestAPI, LeaveRequestCommentAPI and
// LeaveCommentAPI. A leave day is reachable when its employee is accessible or the user's own; the allowed actions of a single day come from the
// leave workflow for the day's own status. Bulk updates check everything for all items first (404 when an id is missing, 403, 400 "Performed
// action not allowed") and run in one transaction. Comments: text required, at most 255 characters, newest last (sorted by creation time).
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveItemService
{
    public const int CommentMax = 255;
    public static readonly IReadOnlyCollection<string> LeaveSortFields = new[] { "leave.date" };
    public static readonly IReadOnlyCollection<string> RequestCommentSortFields = new[] { "leaveRequestComment.createdAt" };
    public static readonly IReadOnlyCollection<string> LeaveCommentSortFields = new[] { "leaveComment.createdAt" };

    private readonly OhrmDbContext _db;
    private readonly LeaveRequestService _requests;
    private readonly EmployeeAccessService _access;
    private readonly LeaveRequestQueries _queries;
    private readonly TimeProvider _clock;

    public LeaveItemService(OhrmDbContext db, LeaveRequestService requests, EmployeeAccessService access, LeaveRequestQueries queries, TimeProvider? clock = null)
    {
        _queries = queries;
        _db = db;
        _requests = requests;
        _access = access;
        _clock = clock ?? TimeProvider.System;
    }

    private static string Ymd(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? Time(TimeSpan? t) => t == null ? null : t.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture);

    /// <summary>checkLeaveAccessible: the employee is accessible or the user's own.</summary>
    private async Task CheckAccessibleAsync(Actor actor, int empNumber, CancellationToken ct)
    {
        if (!await _access.IsAccessibleAsync(actor, empNumber, ct))
        {
            throw new ForbiddenApiException();
        }
    }

    private Task<LeaveRow?> FindLeaveAsync(int id, CancellationToken ct)
    {
        return _db.Leaves.AsNoTracking().Include(l => l.LeaveType).Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == id, ct);
    }

    private async Task<LastCommentView?> LastCommentOfAsync(int leaveId, CancellationToken ct)
    {
        var c = await _db.LeaveComments.AsNoTracking().Where(x => x.LeaveId == leaveId).OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        return c == null ? null : new LastCommentView(c.Id, c.Comment, Ymd(c.CreatedAt ?? default), (c.CreatedAt ?? default).ToString("HH:mm", CultureInfo.InvariantCulture));
    }

    /// <summary>OverlapLeaveModel: a leave day; without its own comment, the last comment of its leave request is shown.</summary>
    public async Task<LeaveView> ToOverlapViewAsync(int leaveId, CancellationToken ct = default)
    {
        var leave = await FindLeaveAsync(leaveId, ct) ?? throw new NotFoundApiException();
        var view = await ToViewAsync(leave, ct);
        if (view.LastComment != null)
        {
            return view;
        }
        var c = await _db.LeaveRequestComments.AsNoTracking().Where(x => x.LeaveRequestId == leave.LeaveRequestId).OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        return c == null ? view : view with { LastComment = new LastCommentView(c.Id, c.Comment, Ymd(c.CreatedAt ?? default), (c.CreatedAt ?? default).ToString("HH:mm", CultureInfo.InvariantCulture)) };
    }

    /// <summary>
    /// GET /employees/leaves (EmployeeLeaveAPI): the leave days of one employee (the user's own by default; a given employee must be accessible or the
    /// user), between the dates (either may be missing), for current/past employees and the statuses (default pending approval, current employees).
    /// </summary>
    public async Task<(PagedResult<EmployeeLeaveView> Page, int EmpNumber)> ListEmployeeLeavesAsync(
        Actor actor, int? empNumber, string? fromDate, string? toDate, string? includeEmployees, IReadOnlyList<int>? statuses, ListQuery q, CancellationToken ct = default)
    {
        var errors = new Dictionary<string, string[]>();
        DateTime? from = null, to = null;
        if (fromDate != null)
        {
            if (EmployeeRules.TryParseDate(fromDate, out var f))
            {
                from = f;
            }
            else
            {
                errors["fromDate"] = new[] { "Should be a date in yyyy-MM-dd format" };
            }
        }
        if (toDate != null)
        {
            if (EmployeeRules.TryParseDate(toDate, out var t))
            {
                to = t;
            }
            else
            {
                errors["toDate"] = new[] { "Should be a date in yyyy-MM-dd format" };
            }
        }
        if (includeEmployees != null && !EmployeeRules.IncludeModes.Contains(includeEmployees))
        {
            errors["includeEmployees"] = new[] { "Should be one of: " + string.Join(", ", EmployeeRules.IncludeModes) };
        }
        if (statuses != null && statuses.Any(x => !LeaveRequestService.AllStatuses.Contains(x)))
        {
            errors["statuses"] = new[] { "Should be one of: " + string.Join(", ", LeaveRequestService.AllStatuses) };
        }
        if (errors.Count == 0 && from != null && to != null && from > to)
        {
            errors["fromDate"] = new[] { "Invalid" };
            errors["toDate"] = new[] { "Invalid" };
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
        int emp;
        if (empNumber != null)
        {
            await _access.RequireAccessibleAsync(actor, empNumber.Value, "empNumber", ct);
            emp = empNumber.Value;
        }
        else
        {
            emp = actor.OwnEmpNumber ?? throw new InvalidOperationException("The user has no employee record.");
        }

        await _queries.MarkApprovedLeaveAsTakenAsync(ct);
        var query = _db.Leaves.AsNoTracking().Include(l => l.LeaveType).Include(l => l.Employee).Where(l => l.EmpNumber == emp);
        if (from != null)
        {
            var f0 = from.Value;
            query = query.Where(l => l.Date >= f0);
        }
        if (to != null)
        {
            var t0 = to.Value;
            query = query.Where(l => l.Date <= t0);
        }
        var mode = includeEmployees ?? "onlyCurrent";
        if (mode == "onlyCurrent")
        {
            query = query.Where(l => l.Employee.TerminationId == null);
        }
        else if (mode == "onlyPast")
        {
            query = query.Where(l => l.Employee.TerminationId != null);
        }
        var wanted = (statuses ?? new[] { LeaveStatuses.PendingApproval }).Select(x => (short?)x).ToList();
        query = query.Where(l => wanted.Contains(l.Status));

        var total = await query.CountAsync(ct);
        var ordered = q.Descending ? query.OrderByDescending(l => l.Date) : query.OrderBy(l => l.Date);
        var paged = ordered.ThenBy(l => l.Id).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var views = new List<EmployeeLeaveView>();
        foreach (var leave in await paged.ToListAsync(ct))
        {
            var v = await ToViewAsync(leave, ct);
            views.Add(new EmployeeLeaveView(v.Id, v.Date, v.LengthHours, v.LengthDays, v.Status, v.LeaveRequest, v.LeaveType, v.StartTime, v.EndTime, v.DurationType));
        }
        return (new PagedResult<EmployeeLeaveView>(views, total), emp);
    }

    // ---- LeaveAPI ------------------------------------------------------------------------------------------------------

    private async Task<LeaveDetailedView> ToDetailedAsync(Actor actor, LeaveRow leave, DateTime firstLeaveOfRequest, CancellationToken ct)
    {
        var names = await _requests.GetStatusNamesAsync(ct);
        var status = (int)(leave.Status ?? 0);
        var rawName = names[status];
        var title = LeaveRequestRules.TitleCase(rawName);
        var allowed = (await _requests.GetAllowedWorkflowsAsync(actor, leave.EmpNumber, leave.LeaveType.Deleted, rawName, ct))
            .Select(w => new AllowedActionView(w.Action, LeaveRequestRules.ActionName(w.Action))).ToList();
        LeaveDuration.DurationMap.TryGetValue(leave.DurationType, out var type);
        var full = type == LeaveDuration.FullDay;
        var date = Ymd(leave.Date ?? default);
        return new LeaveDetailedView(
            leave.Id,
            new LeaveDatesView(date, date, new LeaveDurationTypeView(leave.DurationType, type), full ? null : Time(leave.StartTime), full ? null : Time(leave.EndTime)),
            (double)(leave.LengthHours ?? 0m),
            await _requests.BalanceForLeaveAsync(leave.EmpNumber, (int)leave.LeaveTypeId, leave.Date ?? default, firstLeaveOfRequest, ct),
            new LeaveStatusLength(status, title, (double)(leave.LengthDays ?? 0m)),
            allowed,
            new EntitlementLeaveType((int)leave.LeaveType.Id, leave.LeaveType.Name, leave.LeaveType.Deleted),
            await LastCommentOfAsync(leave.Id, ct));
    }

    private async Task<LeaveView> ToViewAsync(LeaveRow leave, CancellationToken ct)
    {
        var names = await _requests.GetStatusNamesAsync(ct);
        var status = (int)(leave.Status ?? 0);
        LeaveDuration.DurationMap.TryGetValue(leave.DurationType, out var type);
        var specify = leave.DurationType == 3;
        return new LeaveView(
            leave.Id, Ymd(leave.Date ?? default), (double)(leave.LengthHours ?? 0m), (double)(leave.LengthDays ?? 0m),
            new LeaveStatusView(status, LeaveRequestRules.TitleCase(names[status])), new LeaveRequestIdView((int)leave.LeaveRequestId),
            new EntitlementLeaveType((int)leave.LeaveType.Id, leave.LeaveType.Name, leave.LeaveType.Deleted),
            specify ? Time(leave.StartTime) : null, specify ? Time(leave.EndTime) : null, new LeaveDurationTypeView(leave.DurationType, type),
            await LastCommentOfAsync(leave.Id, ct));
    }

    /// <summary>GET /leave-requests/{id}/leaves: the leave days of one request, with the employee and the first and last date as meta.</summary>
    public async Task<LeaveListResult> ListLeavesAsync(Actor actor, int leaveRequestId, ListQuery q, CancellationToken ct = default)
    {
        var request = await _requests.GetRequestAsync(leaveRequestId, ct) ?? throw new NotFoundApiException();
        await _requests.CheckAccessibleAsync(actor, request, false, ct);
        var all = await _db.Leaves.AsNoTracking().Where(l => l.LeaveRequestId == request.Id).OrderBy(l => l.Date).ThenBy(l => l.Id).ToListAsync(ct);
        var query = _db.Leaves.AsNoTracking().Include(l => l.LeaveType).Include(l => l.Employee).Where(l => l.LeaveRequestId == request.Id);
        var total = await query.CountAsync(ct);
        var ordered = q.Descending ? query.OrderByDescending(l => l.Date) : query.OrderBy(l => l.Date);
        var paged = ordered.ThenBy(l => l.Id).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var first = all[0].Date ?? default;
        var views = new List<LeaveDetailedView>();
        foreach (var leave in await paged.ToListAsync(ct))
        {
            views.Add(await ToDetailedAsync(actor, leave, first, ct));
        }
        var e = request.Employee;
        return new LeaveListResult(
            new PagedResult<LeaveDetailedView>(views, total),
            new LeaveRequestEmployeeView(e.EmpNumber, e.LastName, e.FirstName, e.MiddleName, e.EmployeeId, e.TerminationId),
            Ymd(first), Ymd(all[^1].Date ?? default));
    }

    private async Task<WorkflowStateMachine> WorkflowForAsync(Actor actor, LeaveRow leave, string action, CancellationToken ct)
    {
        var names = await _requests.GetStatusNamesAsync(ct);
        var items = await _requests.GetAllowedWorkflowsAsync(actor, leave.EmpNumber, leave.LeaveType.Deleted, names[(int)(leave.Status ?? 0)], ct);
        return items.FirstOrDefault(w => w.Action == action) ?? throw new BadRequestApiException("Performed action not allowed");
    }

    /// <summary>PUT /leaves/{leaveId}: one action on one leave day.</summary>
    public async Task<LeaveView> ChangeLeaveAsync(Actor actor, int leaveId, string? action, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(action))
        {
            throw new InvalidParamApiException("action", "Required");
        }
        var leave = await FindLeaveAsync(leaveId, ct) ?? throw new NotFoundApiException();
        await CheckAccessibleAsync(actor, leave.EmpNumber, ct);
        var workflow = await WorkflowForAsync(actor, leave, action, ct);
        await _requests.ChangeLeavesStatusAsync(new[] { leave.Id }, workflow, ct);
        return await ToViewAsync((await FindLeaveAsync(leaveId, ct))!, ct);
    }

    /// <summary>PUT /leaves/bulk: the actions are grouped by action; the workflow item of the first leave of a group applies to all of it.</summary>
    public async Task<IReadOnlyList<LeaveView>> BulkLeavesAsync(Actor actor, IReadOnlyList<BulkAction> items, CancellationToken ct = default)
    {
        var map = ToMap(items, "leave id");
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var ids = map.Keys.ToList();
            var leaves = await _db.Leaves.AsNoTracking().Include(l => l.LeaveType).Include(l => l.Employee).Where(l => ids.Contains(l.Id)).ToListAsync(ct);
            if (leaves.Count != map.Count)
            {
                throw new NotFoundApiException();
            }
            foreach (var leave in leaves)
            {
                await CheckAccessibleAsync(actor, leave.EmpNumber, ct);
            }
            var groups = new Dictionary<string, List<LeaveRow>>();
            foreach (var leave in leaves)
            {
                var action = map[leave.Id];
                await WorkflowForAsync(actor, leave, action, ct);
                if (!groups.TryGetValue(action, out var list))
                {
                    list = new List<LeaveRow>();
                    groups[action] = list;
                }
                list.Add(leave);
            }
            foreach (var (action, list) in groups)
            {
                var workflow = await WorkflowForAsync(actor, list[0], action, ct);
                await _requests.ChangeLeavesStatusAsync(list.Select(l => l.Id).ToList(), workflow, ct);
            }
            await tx.CommitAsync(ct);
            var result = new List<LeaveView>();
            foreach (var id in ids)
            {
                result.Add(await ToViewAsync((await FindLeaveAsync(id, ct))!, ct));
            }
            return result;
        }
        catch (Exception e) when (e is not NotFoundApiException and not ForbiddenApiException and not BadRequestApiException and not OperationCanceledException)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("The bulk update failed", e);
        }
    }

    /// <summary>PUT /employees/leave-requests/bulk: one action per leave request; every request needs a single status and an allowed action.</summary>
    public async Task<IReadOnlyList<LeaveRequestView>> BulkRequestsAsync(Actor actor, IReadOnlyList<BulkAction> items, CancellationToken ct = default)
    {
        var map = ToMap(items, "leave request id");
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var ids = map.Keys.Select(i => (uint)i).ToList();
            var requests = await _db.LeaveRequests.Include(r => r.LeaveType).Include(r => r.Employee).Where(r => ids.Contains(r.Id)).ToListAsync(ct);
            if (requests.Count != map.Count)
            {
                throw new NotFoundApiException();
            }
            foreach (var request in requests)
            {
                await _requests.CheckAccessibleAsync(actor, request, false, ct);
            }
            foreach (var request in requests)
            {
                await _requests.ChangeStatusAsync(actor, request, map[(int)request.Id], ct, multipleStatusMessage: "Leave request have multiple status");
            }
            await tx.CommitAsync(ct);
            var fresh = await _db.LeaveRequests.AsNoTracking().Include(r => r.LeaveType).Where(r => ids.Contains(r.Id)).ToListAsync(ct);
            return fresh.Select(LeaveRequestService.ToView).ToList();
        }
        catch (Exception e) when (e is not NotFoundApiException and not ForbiddenApiException and not BadRequestApiException and not OperationCanceledException)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("The bulk update failed", e);
        }
    }

    private static Dictionary<int, string> ToMap(IReadOnlyList<BulkAction> items, string what)
    {
        var errors = new Dictionary<string, string[]>();
        if (items == null || items.Any(i => i.Id <= 0 || i.Action == null))
        {
            errors["data"] = new[] { "Invalid" };
            throw new InvalidParamApiException(errors);
        }
        var map = new Dictionary<int, string>();
        foreach (var item in items)
        {
            if (!map.TryAdd(item.Id, item.Action!))
            {
                throw new BadRequestApiException("Multiple actions defined for the " + what + ": " + item.Id);
            }
        }
        return map;
    }

    // ---- comments ------------------------------------------------------------------------------------------------------

    private static CommentView ToComment(int id, int ownerId, DateTime? createdAt, Employee? by, string? comment)
    {
        var at = createdAt ?? default;
        return new CommentView(
            id, ownerId, Ymd(at), at.ToString("HH:mm", CultureInfo.InvariantCulture),
            by == null ? null : new LeaveRequestEmployeeView(by.EmpNumber, by.LastName, by.FirstName, by.MiddleName, by.EmployeeId, by.TerminationId), comment);
    }

    private static void CheckComment(string? comment)
    {
        if (comment == null)
        {
            throw new InvalidParamApiException("comment", "Required");
        }
        if (comment.Length > CommentMax)
        {
            throw new InvalidParamApiException("comment", "Should not exceed " + CommentMax + " characters");
        }
    }

    public async Task<PagedResult<CommentView>> ListRequestCommentsAsync(Actor actor, int leaveRequestId, ListQuery q, CancellationToken ct = default)
    {
        var request = await _requests.GetRequestAsync(leaveRequestId, ct) ?? throw new NotFoundApiException();
        await _requests.CheckAccessibleAsync(actor, request, false, ct);
        var query = _db.LeaveRequestComments.AsNoTracking().Include(c => c.CreatedByEmployee).Where(c => c.LeaveRequestId == request.Id);
        var total = await query.CountAsync(ct);
        var ordered = q.Descending ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt);
        var paged = ordered.ThenBy(c => c.Id).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var rows = await paged.ToListAsync(ct);
        return new PagedResult<CommentView>(rows.Select(c => ToComment(c.Id, (int)c.LeaveRequestId, c.CreatedAt, c.CreatedByEmployee, c.Comment)).ToList(), total);
    }

    public async Task<CommentView> AddRequestCommentAsync(Actor actor, int leaveRequestId, string? comment, CancellationToken ct = default)
    {
        CheckComment(comment);
        var request = await _requests.GetRequestAsync(leaveRequestId, ct) ?? throw new NotFoundApiException();
        await _requests.CheckAccessibleAsync(actor, request, false, ct);
        var row = new LeaveRequestComment
        {
            LeaveRequestId = request.Id, Comment = comment, CreatedAt = _clock.GetUtcNow().UtcDateTime,
            CreatedByEmpNumber = actor.OwnEmpNumber, CreatedById = actor.User.UserId,
        };
        _db.LeaveRequestComments.Add(row);
        await _db.SaveChangesAsync(ct);
        var by = actor.OwnEmpNumber == null ? null : await _db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.EmpNumber == actor.OwnEmpNumber, ct);
        return ToComment(row.Id, leaveRequestId, row.CreatedAt, by, row.Comment);
    }

    public async Task<PagedResult<CommentView>> ListLeaveCommentsAsync(Actor actor, int leaveId, ListQuery q, CancellationToken ct = default)
    {
        var leave = await FindLeaveAsync(leaveId, ct) ?? throw new NotFoundApiException();
        await CheckAccessibleAsync(actor, leave.EmpNumber, ct);
        var query = _db.LeaveComments.AsNoTracking().Include(c => c.CreatedByEmployee).Where(c => c.LeaveId == leaveId);
        var total = await query.CountAsync(ct);
        var ordered = q.Descending ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt);
        var paged = ordered.ThenBy(c => c.Id).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var rows = await paged.ToListAsync(ct);
        return new PagedResult<CommentView>(rows.Select(c => ToComment(c.Id, c.LeaveId, c.CreatedAt, c.CreatedByEmployee, c.Comment)).ToList(), total);
    }

    public async Task<CommentView> AddLeaveCommentAsync(Actor actor, int leaveId, string? comment, CancellationToken ct = default)
    {
        CheckComment(comment);
        var leave = await FindLeaveAsync(leaveId, ct) ?? throw new NotFoundApiException();
        await CheckAccessibleAsync(actor, leave.EmpNumber, ct);
        var row = new LeaveComment
        {
            LeaveId = leaveId, Comment = comment, CreatedAt = _clock.GetUtcNow().UtcDateTime,
            CreatedByEmpNumber = actor.OwnEmpNumber, CreatedById = actor.User.UserId,
        };
        _db.LeaveComments.Add(row);
        await _db.SaveChangesAsync(ct);
        var by = actor.OwnEmpNumber == null ? null : await _db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.EmpNumber == actor.OwnEmpNumber, ct);
        return ToComment(row.Id, leaveId, row.CreatedAt, by, row.Comment);
    }
}
