using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Core.Pim;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

public sealed record BalanceBreakdownDay(double Balance, string Date, double Length, LeaveStatusKey? Status);

public sealed record LeaveStatusKey(int Key, string Name);

public sealed record BalanceBreakdownPeriod(LeavePeriodView? Period, LeaveBalanceView? Balance, IReadOnlyList<BalanceBreakdownDay> Leaves);

public sealed record BalanceBreakdown(bool Negative, IReadOnlyList<BalanceBreakdownPeriod> Breakdown);

public sealed record TypeBalanceResult(object Result, LeaveRequestEmployeeView? Employee, LeaveTypeView? LeaveType);

public sealed record UsageBreakdownView(double Entitled, double Used, double Scheduled, double Pending, double Taken, double Balance);

public sealed record EmployeeTypeBalance(EntitlementLeaveType LeaveType, UsageBreakdownView? UsageBreakdown, string? FromDate, string? ToDate);

public sealed record OverlapResult(IReadOnlyList<LeaveView> Leaves, int EmpNumber, bool IsWorkShiftLengthExceeded);

/// <summary>Pure part of the balance breakdown (LeaveBalanceAPI::getNormalizedLeaveBalanceResult).</summary>
public static class LeaveBalanceBreakdownRules
{
    /// <summary>
    /// The "as at" and end dates for the balance of a period: the first and last day of the request inside the period; for a period with a
    /// single day the end stays the end of the period (the original takes the last key after removing the first one).
    /// </summary>
    public static (DateTime AsAt, DateTime End) Limits(LeavePeriod period, IReadOnlyList<DateTime> days)
    {
        var asAt = days.Count > 0 ? days[0] : period.StartDate;
        var end = days.Count > 1 ? days[^1] : period.EndDate;
        return (asAt, end);
    }

    /// <summary>The running balance after each day: days with a length lower the balance, holidays and weekends only appear.</summary>
    public static (List<(DateTime Date, double Balance, double Length)> Rows, double Final) Running(double balance, IEnumerable<(DateTime Date, double Length)> days)
    {
        var rows = new List<(DateTime, double, double)>();
        foreach (var (date, length) in days)
        {
            if (length > 0)
            {
                balance -= length;
            }
            rows.Add((date, balance, length));
        }
        return (rows, balance);
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Leave balances and eligible leave types, following OrangeHRM 5.9.1 LeaveBalanceAPI, EmployeeLeaveBalanceAPI, EligibleLeaveTypeAPI and
// LeaveOverlapAPI. The employee defaults to the signed-in user and, when given, must be accessible (422).
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveBalanceEndpointService
{
    private readonly OhrmDbContext _db;
    private readonly LeaveEntitlementService _entitlements;
    private readonly LeavePeriodService _periods;
    private readonly WorkScheduleService _schedules;
    private readonly LeaveRequestQueries _queries;
    private readonly LeaveRequestService _requests;
    private readonly LeaveItemService _items;
    private readonly EmployeeAccessService _access;
    private readonly TimeProvider _clock;

    public LeaveBalanceEndpointService(
        OhrmDbContext db, LeaveEntitlementService entitlements, LeavePeriodService periods, WorkScheduleService schedules, LeaveRequestQueries queries,
        LeaveRequestService requests, LeaveItemService items, EmployeeAccessService access, TimeProvider? clock = null)
    {
        _db = db;
        _entitlements = entitlements;
        _periods = periods;
        _schedules = schedules;
        _queries = queries;
        _requests = requests;
        _items = items;
        _access = access;
        _clock = clock ?? TimeProvider.System;
    }

    private static string Ymd(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task<int> ResolveEmployeeAsync(Actor actor, int? empNumber, CancellationToken ct)
    {
        if (empNumber != null)
        {
            if (empNumber <= 0)
            {
                throw new InvalidParamApiException("empNumber", "Should be a positive number");
            }
            await _access.RequireAccessibleAsync(actor, empNumber.Value, "empNumber", ct);
            return empNumber.Value;
        }
        return actor.OwnEmpNumber ?? throw new InvalidOperationException("The user has no employee record.");
    }

    private static LeaveBalanceView ToView(LeaveBalanceResult b) =>
        new((double)b.Entitled, (double)b.Used, (double)b.Scheduled, (double)b.Pending, (double)b.Taken, (double)b.Balance, b.YmdAsAtDate, b.YmdEndDate);

    // ---- eligible leave types ------------------------------------------------------------------------------------------

    /// <summary>getEligibleLeaveTypesByEmpNumber: leave types with entitlement (and, with includeAllocated, those the employee has any request for).</summary>
    public async Task<(IReadOnlyList<LeaveTypeView> Items, int EmpNumber)> EligibleAsync(Actor actor, int? empNumber, bool? includeAllocated, CancellationToken ct = default)
    {
        if (includeAllocated == null)
        {
            throw new InvalidParamApiException("includeAllocated", "Required");
        }
        var emp = await ResolveEmployeeAsync(actor, empNumber, ct);
        var types = await _db.LeaveTypes.AsNoTracking().Where(t => !t.Deleted).OrderBy(t => t.Name).ToListAsync(ct);
        var result = new List<LeaveTypeView>();
        foreach (var type in types)
        {
            if (includeAllocated.Value && await _db.LeaveRequests.AnyAsync(r => r.EmpNumber == emp && r.LeaveTypeId == type.Id, ct))
            {
                result.Add(new LeaveTypeView((int)type.Id, type.Name, type.Deleted, type.Situational));
                continue;
            }
            var balance = await _entitlements.GetLeaveBalanceAsync(emp, (int)type.Id, null, null, ct);
            if (balance.Entitled > 0)
            {
                result.Add(new LeaveTypeView((int)type.Id, type.Name, type.Deleted, type.Situational));
            }
        }
        return (result, emp);
    }

    // ---- balances of an employee for all leave types -------------------------------------------------------------------

    public async Task<(IReadOnlyList<EmployeeTypeBalance> Items, int Total, int EmpNumber)> EmployeeBalancesAsync(
        Actor actor, int? empNumber, string? fromDate, string? toDate, ListQuery q, CancellationToken ct = default)
    {
        var errors = new Dictionary<string, string[]>();
        DateTime? from = null, to = null;
        if ((fromDate == null) != (toDate == null))
        {
            errors["fromDate"] = new[] { "Invalid" };
            errors["toDate"] = new[] { "Invalid" };
        }
        else if (fromDate != null)
        {
            if (!EmployeeRules.TryParseDate(fromDate, out var f))
            {
                errors["fromDate"] = new[] { "Should be a date in yyyy-MM-dd format" };
            }
            else
            {
                from = f;
            }
            if (!EmployeeRules.TryParseDate(toDate, out var t))
            {
                errors["toDate"] = new[] { "Should be a date in yyyy-MM-dd format" };
            }
            else
            {
                to = t;
            }
            if (from != null && to != null && from > to)
            {
                errors["fromDate"] = new[] { "Invalid" };
                errors["toDate"] = new[] { "Invalid" };
            }
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
        var emp = await ResolveEmployeeAsync(actor, empNumber, ct);
        if (from == null || to == null)
        {
            var current = await _periods.GetCurrentLeavePeriodAsync(ct) ?? throw new BadRequestApiException("Leave Period Start Date Is Not Defined.");
            from = current.StartDate;
            to = current.EndDate;
        }

        var types = _db.LeaveTypes.AsNoTracking().Where(t => !t.Deleted);
        var total = await types.CountAsync(ct);
        var ordered = q.Descending ? types.OrderByDescending(t => t.Name) : types.OrderBy(t => t.Name);
        var paged = ordered.ThenBy(t => t.Id).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var page = await paged.ToListAsync(ct);

        var f0 = from.Value;
        var t0 = to.Value;
        var used = await _db.Leaves.AsNoTracking().Where(l => l.EmpNumber == emp && l.Date >= f0 && l.Date <= t0 && !l.LeaveType.Deleted).Select(l => l.LeaveTypeId).Distinct().ToListAsync(ct);
        var entitled = await _db.LeaveEntitlements.AsNoTracking().Where(e => e.EmpNumber == emp && e.FromDate >= f0 && e.ToDate <= t0 && !e.LeaveType.Deleted).Select(e => e.LeaveTypeId).Distinct().ToListAsync(ct);
        var typeIds = used.Union(entitled).ToHashSet();

        var result = new List<EmployeeTypeBalance>();
        foreach (var type in page)
        {
            UsageBreakdownView? usage = null;
            string? balanceFrom = null, balanceTo = null;
            if (typeIds.Contains(type.Id))
            {
                var b = await _entitlements.GetLeaveBalanceAsync(emp, (int)type.Id, f0, t0, ct);
                usage = new UsageBreakdownView((double)b.Entitled, (double)b.Used, (double)b.Scheduled, (double)b.Pending, (double)b.Taken, (double)b.Balance);
                balanceFrom = b.YmdAsAtDate;
                balanceTo = b.YmdEndDate;
            }
            result.Add(new EmployeeTypeBalance(new EntitlementLeaveType((int)type.Id, type.Name, type.Deleted), usage, balanceFrom, balanceTo));
        }
        return (result, total, emp);
    }

    // ---- balance of one leave type, optionally for an applied date range -----------------------------------------------

    private static (DateTime? From, DateTime? To) ParseRange(LeaveRequestInput input)
    {
        var errors = new Dictionary<string, string[]>();
        DateTime? from = null, to = null;
        if ((input.FromDate == null) != (input.ToDate == null))
        {
            errors[input.FromDate == null ? "fromDate" : "toDate"] = new[] { "Required" };
        }
        else if (input.FromDate != null)
        {
            if (!EmployeeRules.TryParseDate(input.FromDate, out var f))
            {
                errors["fromDate"] = new[] { "Should be a date in yyyy-MM-dd format" };
            }
            else
            {
                from = f;
            }
            if (!EmployeeRules.TryParseDate(input.ToDate, out var t))
            {
                errors["toDate"] = new[] { "Should be a date in yyyy-MM-dd format" };
            }
            else
            {
                to = t;
            }
            foreach (var (k, v) in LeaveRequestParams.Validate(input, from, to))
            {
                errors[k] = v;
            }
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
        return (from, to);
    }

    public async Task<TypeBalanceResult> BalanceOfTypeAsync(Actor actor, int leaveTypeId, int? empNumber, LeaveRequestInput input, CancellationToken ct = default)
    {
        var (from, to) = ParseRange(input);
        var emp = await ResolveEmployeeAsync(actor, empNumber, ct);
        object result;
        var periods = new List<(LeavePeriod? Period, List<(DateTime Date, double Length, LeaveStatusKey? Status)> Days)>();
        if (from != null && to != null)
        {
            periods = await BreakdownForRangeAsync(emp, leaveTypeId, input, from.Value, to.Value, ct);
        }
        if (periods.Count > 0)
        {
            result = await NormalizeAsync(periods, emp, leaveTypeId, ct);
        }
        else
        {
            var asAt = from ?? _clock.GetUtcNow().UtcDateTime;
            result = new { balance = ToView(await _entitlements.GetLeaveBalanceAsync(emp, leaveTypeId, asAt, to, ct)) };
        }
        var employee = await _db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.EmpNumber == emp, ct);
        var type = await _db.LeaveTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == (uint)leaveTypeId, ct);
        return new TypeBalanceResult(
            result,
            employee == null ? null : new LeaveRequestEmployeeView(employee.EmpNumber, employee.LastName, employee.FirstName, employee.MiddleName, employee.EmployeeId, employee.TerminationId),
            type == null ? null : new LeaveTypeView((int)type.Id, type.Name, type.Deleted, type.Situational));
    }

    private async Task<List<(LeavePeriod? Period, List<(DateTime Date, double Length, LeaveStatusKey? Status)> Days)>> BreakdownForRangeAsync(
        int emp, int leaveTypeId, LeaveRequestInput input, DateTime from, DateTime to, CancellationToken ct)
    {
        var parameter = LeaveRequestParams.Build(emp, new LeaveRequestInput(leaveTypeId, input.FromDate, input.ToDate, input.Comment, input.Duration, input.EndDuration, input.PartialOption), from, to);
        var schedule = await _schedules.GetAsync(emp, from, to, ct);
        var days = LeaveAllocationRules.CreateLeaveDays(parameter, schedule, (weekend, holiday, _) => LeaveAllocationService.StatusOf(true, weekend, holiday, LeaveStatuses.PendingApproval));
        var names = await _requests.GetStatusNamesAsync(ct);

        var groups = new List<(LeavePeriod? Period, List<(DateTime, double, LeaveStatusKey?)> Days)>();
        var first = await _entitlements.GetLeavePeriodAsync(from, ct);
        groups.Add((first, new List<(DateTime, double, LeaveStatusKey?)>()));
        foreach (var day in days)
        {
            var current = groups[^1];
            if (current.Period != null && day.Date > current.Period.EndDate)
            {
                groups.Add((await _entitlements.GetLeavePeriodAsync(day.Date, ct), new List<(DateTime, double, LeaveStatusKey?)>()));
                current = groups[^1];
            }
            var holiday = day.Status == LeaveStatuses.Weekend || day.Status == LeaveStatuses.Holiday;
            current.Days.Add((day.Date, holiday ? 0 : day.LengthDays, holiday ? new LeaveStatusKey(day.Status, LeaveRequestRules.TitleCase(names[day.Status])) : null));
        }
        return groups;
    }

    private async Task<BalanceBreakdown> NormalizeAsync(
        List<(LeavePeriod? Period, List<(DateTime Date, double Length, LeaveStatusKey? Status)> Days)> periods, int emp, int leaveTypeId, CancellationToken ct)
    {
        var negative = false;
        var result = new List<BalanceBreakdownPeriod>();
        foreach (var (period, days) in periods)
        {
            if (period == null)
            {
                negative = true;
                result.Add(new BalanceBreakdownPeriod(null, null, Array.Empty<BalanceBreakdownDay>()));
                continue;
            }
            var (asAt, end) = LeaveBalanceBreakdownRules.Limits(period, days.Select(d => d.Date).ToList());
            var balance = await _entitlements.GetLeaveBalanceAsync(emp, leaveTypeId, asAt, end, ct);
            var (rows, final) = LeaveBalanceBreakdownRules.Running((double)balance.Balance, days.Select(d => (d.Date, d.Length)));
            var leaves = rows.Select((r, i) => new BalanceBreakdownDay(r.Balance, Ymd(r.Date), r.Length, days[i].Status)).ToList();
            if (final < 0)
            {
                negative = true;
            }
            result.Add(new BalanceBreakdownPeriod(new LeavePeriodView(period.YmdStartDate, period.YmdEndDate), ToView(balance), leaves));
        }
        return new BalanceBreakdown(negative, result);
    }

    // ---- overlapping leave ---------------------------------------------------------------------------------------------

    public async Task<OverlapResult> OverlapAsync(Actor actor, int? empNumber, LeaveRequestInput input, CancellationToken ct = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (!EmployeeRules.TryParseDate(input.FromDate, out var from))
        {
            errors["fromDate"] = new[] { input.FromDate == null ? "Required" : "Should be a date in yyyy-MM-dd format" };
        }
        if (!EmployeeRules.TryParseDate(input.ToDate, out var to))
        {
            errors["toDate"] = new[] { input.ToDate == null ? "Required" : "Should be a date in yyyy-MM-dd format" };
        }
        if (errors.Count == 0)
        {
            foreach (var (k, v) in LeaveRequestParams.Validate(input, from, to))
            {
                errors[k] = v;
            }
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
        await _queries.MarkApprovedLeaveAsTakenAsync(ct);
        var emp = await ResolveEmployeeAsync(actor, empNumber, ct);
        var parameter = LeaveRequestParams.Build(emp, input, from, to);
        var schedule = await _schedules.GetAsync(emp, from, to, ct);
        var w = LeaveAllocationRules.OverlapWindows(parameter, schedule);
        var overlapping = await _queries.GetOverlappingLeaveAsync(from, to, emp, w.StartDayStart, w.StartDayEnd, w.AllPartialDays, w.EndDayStart, w.EndDayEnd, ct);
        var exceeded = false;
        if (overlapping.Count == 0)
        {
            var existing = new Dictionary<DateTime, double>();
            foreach (var date in LeaveAllocationRules.DateRange(from, to))
            {
                existing[date] = await _queries.GetTotalLeaveDurationAsync(emp, date, ct) ?? 0;
            }
            var dates = LeaveAllocationRules.WorkShiftExceededDates(parameter, schedule, d => existing[d.Date]);
            if (dates.Count > 0)
            {
                exceeded = true;
                overlapping = await _queries.GetLeavesByEmpNumberAndDatesAsync(emp, dates, ct);
            }
        }
        var views = new List<LeaveView>();
        foreach (var leave in overlapping)
        {
            views.Add(await _items.ToOverlapViewAsync(leave.Id, ct));
        }
        return new OverlapResult(views, emp, exceeded);
    }
}
