using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

/// <summary>Leave statuses (Leave::LEAVE_STATUS_*).</summary>
public static class LeaveStatuses
{
    public const int Rejected = -1;
    public const int Cancelled = 0;
    public const int PendingApproval = 1;
    public const int Approved = 2;
    public const int Taken = 3;
    public const int Weekend = 4;
    public const int Holiday = 5;

    /// <summary>LeaveEntitlementDao::getPendingStatusIds.</summary>
    public static readonly int[] PendingIds = { PendingApproval };
}

/// <summary>The entitlement types (LeaveEntitlement::ENTITLEMENT_TYPE_*).</summary>
public static class EntitlementTypes
{
    public const int Add = 1;
}

public sealed record EntitlementSearch(int? EmpNumber, IReadOnlyList<int>? EmpNumbers, int? LeaveTypeId, DateTime? FromDate, DateTime? ToDate, bool? LeaveTypeDeleted);

/// <summary>A leave day that is not (completely) covered by entitlements (LeaveWithDaysLeft).</summary>
public sealed record LeaveWithDaysLeft(int Id, DateTime? Date, decimal? LengthHours, decimal LengthDays, int? Status, int LeaveTypeId, int EmpNumber, decimal DaysLeft);

/// <summary>The balance of one employee and leave type (Entitlement/LeaveBalance).</summary>
public sealed record LeaveBalanceResult(decimal Entitled, decimal Used, decimal Scheduled, decimal Pending, decimal Taken, decimal Balance, DateTime AsAtDate, DateTime? EndDate)
{
    public string YmdAsAtDate => AsAtDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public string? YmdEndDate => EndDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>Pure arithmetic of the leave balance.</summary>
public static class LeaveBalanceMath
{
    /// <summary>LeaveBalance::updateBalance: entitled - (scheduled + taken), minus the pending days when the configuration includes them.</summary>
    public static decimal Balance(decimal entitled, decimal scheduled, decimal taken, decimal pending, bool includePending)
    {
        var balance = entitled - (scheduled + taken);
        return includePending ? balance - pending : balance;
    }

    /// <summary>
    /// getLeaveWithoutEntitlementDateLimitsForLeaveBalance: the period of the "as at" date gives the start; the end is the end of the period of the
    /// balance end date, or the end of the first period when there is none. Null when the date has no period.
    /// </summary>
    public static (DateTime Start, DateTime End)? DateLimits(LeavePeriod? startPeriod, LeavePeriod? endPeriod)
    {
        if (startPeriod == null)
        {
            return null;
        }
        return (startPeriod.StartDate, endPeriod?.EndDate ?? startPeriod.EndDate);
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Entitlements, following OrangeHRM 5.9.1 LeaveEntitlementService/LeaveEntitlementDao and the FIFO strategy (EntitlementConsumptionStrategy).
// Saving an entitlement also links the employee's leave days that had no entitlement to it (linkLeaveToUnusedLeaveEntitlement); note that the
// original LOWERS days_used by the linked days there (see docs/findings.md). The consumption of entitlements when leave is created or cancelled
// (handleLeaveCreate / handleLeaveCancel) belongs to the leave request stage.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveEntitlementService
{
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "entitlement.fromDate", "leaveType.name" };

    private readonly OhrmDbContext _db;
    private readonly LeaveConfigurationService _config;
    private readonly LeavePeriodService _periods;
    private readonly TimeProvider _clock;

    public LeaveEntitlementService(OhrmDbContext db, LeaveConfigurationService config, LeavePeriodService periods, TimeProvider? clock = null)
    {
        _db = db;
        _config = config;
        _periods = periods;
        _clock = clock ?? TimeProvider.System;
    }

    private DateTime Now() => _clock.GetUtcNow().UtcDateTime;

    // ---- queries -------------------------------------------------------------------------------------------------------

    private IQueryable<LeaveEntitlement> Filtered(EntitlementSearch s)
    {
        IQueryable<LeaveEntitlement> q = _db.LeaveEntitlements.AsNoTracking().Where(e => !e.Deleted);
        if (s.EmpNumber != null)
        {
            q = q.Where(e => e.EmpNumber == s.EmpNumber);
        }
        if (s.EmpNumbers is { Count: > 0 })
        {
            var numbers = s.EmpNumbers.ToList();
            q = q.Where(e => numbers.Contains(e.EmpNumber));
        }
        if (s.LeaveTypeId != null)
        {
            var type = (uint)s.LeaveTypeId.Value;
            q = q.Where(e => e.LeaveTypeId == type);
        }
        if (s.FromDate != null)
        {
            var from = s.FromDate.Value;
            q = q.Where(e => e.FromDate >= from);
        }
        if (s.ToDate != null)
        {
            var to = s.ToDate.Value;
            q = q.Where(e => e.ToDate <= to);
        }
        if (s.LeaveTypeDeleted != null)
        {
            var deleted = s.LeaveTypeDeleted.Value;
            q = q.Where(e => e.LeaveType.Deleted == deleted);
        }
        return q;
    }

    public async Task<PagedResult<LeaveEntitlement>> SearchAsync(EntitlementSearch s, ListQuery q, CancellationToken ct = default)
    {
        var query = Filtered(s);
        var total = await query.CountAsync(ct);
        IOrderedQueryable<LeaveEntitlement> ordered = q.SortField == "leaveType.name"
            ? (q.Descending ? query.OrderByDescending(e => e.LeaveType.Name) : query.OrderBy(e => e.LeaveType.Name))
            : (q.Descending ? query.OrderByDescending(e => e.FromDate) : query.OrderBy(e => e.FromDate));
        var paged = ordered.ThenBy(e => e.Id).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        return new PagedResult<LeaveEntitlement>(await paged.Include(e => e.LeaveType).Include(e => e.Employee).Include(e => e.EntitlementTypeNav).ToListAsync(ct), total);
    }

    /// <summary>Sum of the entitled days of the matching entitlements (null when there are none).</summary>
    public async Task<decimal?> SumAsync(EntitlementSearch s, CancellationToken ct = default)
    {
        return await Filtered(s).Select(e => (decimal?)e.NoOfDays).SumAsync(ct);
    }

    public Task<LeaveEntitlement?> GetAsync(int id, CancellationToken ct = default)
    {
        return _db.LeaveEntitlements.Include(e => e.LeaveType).Include(e => e.Employee).Include(e => e.EntitlementTypeNav).FirstOrDefaultAsync(e => e.Id == (uint)id, ct);
    }

    public async Task<IReadOnlyList<int>> GetExistingIdsAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var wanted = ids.Select(i => (uint)i).ToList();
        return (await _db.LeaveEntitlements.Where(e => wanted.Contains(e.Id) && !e.Deleted).Select(e => e.Id).ToListAsync(ct)).Select(i => (int)i).ToList();
    }

    /// <summary>isDeletable: an entitlement that has been used cannot be deleted.</summary>
    public static bool IsDeletable(LeaveEntitlement e) => !(e.DaysUsed > 0);

    public async Task<IReadOnlyList<int>> GetDeletableIdsAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var wanted = ids.Select(i => (uint)i).ToList();
        var rows = await _db.LeaveEntitlements.AsNoTracking().Where(e => wanted.Contains(e.Id)).ToListAsync(ct);
        return rows.Where(IsDeletable).Select(e => (int)e.Id).ToList();
    }

    /// <summary>Marks the entitlements as deleted (deleteLeaveEntitlements); returns the number of rows.</summary>
    public async Task<int> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var wanted = ids.Select(i => (uint)i).ToList();
        var rows = await _db.LeaveEntitlements.Where(e => wanted.Contains(e.Id)).ToListAsync(ct);
        foreach (var row in rows)
        {
            row.Deleted = true;
        }
        await _db.SaveChangesAsync(ct);
        return rows.Count;
    }

    /// <summary>getMatchingEntitlements: the employee's entitlements with exactly these dates and leave type.</summary>
    public async Task<List<LeaveEntitlement>> GetMatchingEntitlementsAsync(int empNumber, DateTime? fromDate, DateTime? toDate, int? leaveTypeId, CancellationToken ct = default)
    {
        var q = _db.LeaveEntitlements.Include(e => e.LeaveType).Include(e => e.Employee).Include(e => e.EntitlementTypeNav).Where(e => !e.Deleted && e.EmpNumber == empNumber);
        if (fromDate != null)
        {
            q = q.Where(e => e.FromDate == fromDate);
        }
        if (toDate != null)
        {
            q = q.Where(e => e.ToDate == toDate);
        }
        if (leaveTypeId != null && leaveTypeId != 0)
        {
            var type = (uint)leaveTypeId.Value;
            q = q.Where(e => e.LeaveTypeId == type);
        }
        return await q.ToListAsync(ct);
    }

    /// <summary>
    /// getValidLeaveEntitlements: the not deleted entitlements with days left that overlap the range. The original joins the three overlap
    /// conditions with OR and the other conditions with AND (so the filters hold for the combined overlap test).
    /// </summary>
    public async Task<List<LeaveEntitlement>> GetValidLeaveEntitlementsAsync(int empNumber, int leaveTypeId, DateTime fromDate, DateTime toDate, CancellationToken ct = default)
    {
        var type = (uint)leaveTypeId;
        return await _db.LeaveEntitlements.AsNoTracking()
            .Where(e => !e.Deleted && e.LeaveTypeId == type && e.EmpNumber == empNumber && e.NoOfDays - e.DaysUsed > 0
                && ((fromDate >= e.FromDate && fromDate <= e.ToDate) || (toDate >= e.FromDate && toDate <= e.ToDate) || (e.FromDate >= fromDate && e.FromDate <= toDate)))
            .OrderBy(e => e.FromDate).ThenBy(e => e.Id).ToListAsync(ct);
    }

    /// <summary>
    /// getLeaveWithoutEntitlements: the employee's leave days of the type in the range that are not rejected, cancelled, weekend or holiday and
    /// still have days left (length_days minus the days linked to entitlements), ordered by employee then date.
    /// </summary>
    public async Task<List<LeaveWithDaysLeft>> GetLeaveWithoutEntitlementsAsync(IReadOnlyList<int> empNumbers, int leaveTypeId, DateTime fromDate, DateTime toDate, CancellationToken ct = default)
    {
        var type = (uint)leaveTypeId;
        var numbers = empNumbers.ToList();
        var skipped = new int?[] { LeaveStatuses.Rejected, LeaveStatuses.Cancelled, LeaveStatuses.Weekend, LeaveStatuses.Holiday };
        var rows = await _db.Leaves.AsNoTracking()
            .Where(l => numbers.Contains(l.EmpNumber) && !skipped.Contains((int?)l.Status) && l.LeaveTypeId == type && l.Date >= fromDate && l.Date <= toDate)
            .Select(l => new
            {
                l.Id, l.Date, l.LengthHours, l.LengthDays, l.Status, l.LeaveTypeId, l.EmpNumber,
                Linked = _db.LeaveLeaveEntitlements.Where(x => x.LeaveId == l.Id).Sum(x => (decimal?)x.LengthDays) ?? 0m,
            })
            .ToListAsync(ct);
        return rows
            .Select(r => new LeaveWithDaysLeft(r.Id, r.Date, r.LengthHours, r.LengthDays ?? 0m, r.Status, (int)r.LeaveTypeId, r.EmpNumber, (r.LengthDays ?? 0m) - r.Linked))
            .Where(r => r.DaysLeft > 0)
            .OrderBy(r => r.EmpNumber).ThenBy(r => r.Date).ToList();
    }

    // ---- saving --------------------------------------------------------------------------------------------------------

    /// <summary>saveLeaveEntitlement: saves, then links leave days without entitlement to the unused part of it.</summary>
    public async Task<LeaveEntitlement> SaveAsync(LeaveEntitlement entitlement, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        if (entitlement.Id == 0)
        {
            _db.LeaveEntitlements.Add(entitlement);
        }
        await _db.SaveChangesAsync(ct);
        await LinkLeaveToUnusedEntitlementAsync(entitlement, ct);
        await tx.CommitAsync(ct);
        return entitlement;
    }

    private async Task LinkLeaveToUnusedEntitlementAsync(LeaveEntitlement entitlement, CancellationToken ct)
    {
        var balance = entitlement.NoOfDays - entitlement.DaysUsed;
        if (balance > 0 && entitlement.ToDate != null)
        {
            var leaves = await GetLeaveWithoutEntitlementsAsync(new[] { entitlement.EmpNumber }, (int)entitlement.LeaveTypeId, entitlement.FromDate, entitlement.ToDate.Value, ct);
            foreach (var leave in leaves)
            {
                var daysToAssign = leave.DaysLeft > balance ? balance : leave.DaysLeft;
                entitlement.DaysUsed -= daysToAssign;
                balance -= daysToAssign;
                await AssignAsync(leave.Id, entitlement.Id, daysToAssign, ct);
                if (balance <= 0)
                {
                    break;
                }
            }
        }
        await _db.SaveChangesAsync(ct);
    }

    private async Task AssignAsync(int leaveId, uint entitlementId, decimal days, CancellationToken ct)
    {
        var link = await _db.LeaveLeaveEntitlements.FirstOrDefaultAsync(l => l.LeaveId == leaveId && l.EntitlementId == entitlementId, ct);
        if (link != null)
        {
            link.LengthDays = (link.LengthDays ?? 0m) + days;
        }
        else
        {
            _db.LeaveLeaveEntitlements.Add(new LeaveLeaveEntitlement { LeaveId = leaveId, EntitlementId = entitlementId, LengthDays = days });
        }
    }

    /// <summary>addEntitlementForEmployee: with a forced leave period an existing "add" entitlement of the same dates is increased instead of adding a new one.</summary>
    public async Task<LeaveEntitlement> AddEntitlementForEmployeeAsync(int? createdByUserId, int empNumber, int leaveTypeId, DateTime fromDate, DateTime toDate, decimal entitlement, CancellationToken ct = default)
    {
        LeaveEntitlement? target = null;
        if (await _config.GetLeavePeriodStatusAsync(ct) == LeavePeriodStatuses.Forced)
        {
            var existing = await GetMatchingEntitlementsAsync(empNumber, fromDate, toDate, leaveTypeId, ct);
            target = existing.FirstOrDefault(e => e.EntitlementType == EntitlementTypes.Add);
            if (target != null)
            {
                target.NoOfDays += entitlement;
            }
        }
        target ??= new LeaveEntitlement { NoOfDays = entitlement, EmpNumber = empNumber, LeaveTypeId = (uint)leaveTypeId };
        target.CreditedDate = Now();
        target.CreatedById = createdByUserId;
        target.EntitlementType = EntitlementTypes.Add;
        target.FromDate = fromDate;
        target.ToDate = toDate;
        await SaveAsync(target, ct);
        return (await GetAsync((int)target.Id, ct))!;
    }

    /// <summary>
    /// bulkAssignLeaveEntitlements: employees that already have an entitlement for the type and the same dates get the days added; the others get a
    /// new one. Returns every touched entitlement and the number saved.
    /// </summary>
    public async Task<(IReadOnlyList<LeaveEntitlement> Entitlements, int SavedCount)> BulkAssignAsync(
        int? createdByUserId, IReadOnlyList<int> empNumbers, int leaveTypeId, DateTime fromDate, DateTime toDate, decimal entitlement, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var all = new Dictionary<int, LeaveEntitlement>();
        var updated = new List<int>();
        var saved = 0;
        var credited = Now();
        var type = (uint)leaveTypeId;

        var existing = await _db.LeaveEntitlements
            .Where(e => !e.Deleted && e.LeaveTypeId == type && e.FromDate >= fromDate && e.ToDate <= toDate && empNumbers.Contains(e.EmpNumber))
            .OrderBy(e => e.Id).ToListAsync(ct);
        foreach (var e in existing)
        {
            if (!all.ContainsKey(e.EmpNumber))
            {
                e.EntitlementType = EntitlementTypes.Add;
                e.NoOfDays += entitlement;
                e.CreditedDate = credited;
                e.CreatedById = createdByUserId;
                updated.Add(e.EmpNumber);
                all[e.EmpNumber] = e;
                saved++;
            }
        }
        foreach (var empNumber in empNumbers.Except(updated))
        {
            if (!all.ContainsKey(empNumber))
            {
                var e = new LeaveEntitlement
                {
                    EmpNumber = empNumber, LeaveTypeId = type, CreditedDate = credited, CreatedById = createdByUserId,
                    EntitlementType = EntitlementTypes.Add, NoOfDays = entitlement, FromDate = fromDate, ToDate = toDate,
                };
                _db.LeaveEntitlements.Add(e);
                all[empNumber] = e;
                saved++;
            }
        }
        await _db.SaveChangesAsync(ct);

        // With a forced period every entitlement has the same dates, so the unlinked leave of all employees can be fetched at once.
        if (await _config.GetLeavePeriodStatusAsync(ct) == LeavePeriodStatuses.Forced)
        {
            await BulkLinkAsync(all, leaveTypeId, fromDate, toDate, ct);
        }
        else
        {
            foreach (var e in all.Values)
            {
                await LinkLeaveToUnusedEntitlementAsync(e, ct);
            }
        }
        await tx.CommitAsync(ct);
        return (all.Values.ToList(), saved);
    }

    private async Task BulkLinkAsync(Dictionary<int, LeaveEntitlement> entitlements, int leaveTypeId, DateTime fromDate, DateTime toDate, CancellationToken ct)
    {
        var leaves = await GetLeaveWithoutEntitlementsAsync(entitlements.Keys.ToList(), leaveTypeId, fromDate, toDate, ct);
        var byEmployee = leaves.GroupBy(l => l.EmpNumber).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var (empNumber, e) in entitlements)
        {
            var balance = e.NoOfDays - e.DaysUsed;
            if (balance > 0 && byEmployee.TryGetValue(empNumber, out var list))
            {
                foreach (var leave in list)
                {
                    var daysToAssign = leave.DaysLeft > balance ? balance : leave.DaysLeft;
                    e.DaysUsed -= daysToAssign;
                    balance -= daysToAssign;
                    await AssignAsync(leave.Id, e.Id, daysToAssign, ct);
                    if (balance <= 0)
                    {
                        break;
                    }
                }
            }
        }
        await _db.SaveChangesAsync(ct);
    }

    // ---- balance -------------------------------------------------------------------------------------------------------

    /// <summary>The period of a date for the balance (the consumption strategy's getLeavePeriod).</summary>
    public Task<LeavePeriod?> GetLeavePeriodAsync(DateTime date, CancellationToken ct = default) => _periods.GetCurrentLeavePeriodByDateAsync(date, ct);

    /// <summary>
    /// getLeaveBalance. With no end date and a forced leave period the end of the period of the as-at date is used. The sums follow the SQL of
    /// the original: per entitlement (to_date on or after the as-at date, and containing the end date when one is given), then the leave days that
    /// have no entitlement inside the period limits. Note that "taken" adds the whole leave length once per linked entitlement row.
    /// </summary>
    public async Task<LeaveBalanceResult> GetLeaveBalanceAsync(int empNumber, int leaveTypeId, DateTime? asAtDate = null, DateTime? date = null, CancellationToken ct = default)
    {
        var asAt = asAtDate ?? Now();
        if (date == null && await _config.GetLeavePeriodStatusAsync(ct) == LeavePeriodStatuses.Forced)
        {
            var period = await GetLeavePeriodAsync(asAt, ct);
            if (period != null)
            {
                date = period.EndDate;
            }
        }
        var type = (uint)leaveTypeId;
        var asAtDay = asAt.Date;
        var pending = LeaveStatuses.PendingIds.Select(i => (int?)i).ToArray();

        var entitlementQuery = _db.LeaveEntitlements.AsNoTracking().Where(e => !e.Deleted && e.EmpNumber == empNumber && e.LeaveTypeId == type && e.ToDate >= asAtDay);
        if (date != null)
        {
            var day = date.Value.Date;
            entitlementQuery = entitlementQuery.Where(e => day >= e.FromDate && day <= e.ToDate);
        }
        var entitlements = await entitlementQuery.Select(e => new { e.Id, e.NoOfDays, e.DaysUsed }).ToListAsync(ct);
        var ids = entitlements.Select(e => e.Id).ToList();
        var links = await _db.LeaveLeaveEntitlements.AsNoTracking().Where(l => ids.Contains(l.EntitlementId))
            .Select(l => new { l.EntitlementId, l.LengthDays, l.Leave.Status, LeaveLength = l.Leave.LengthDays }).ToListAsync(ct);

        decimal entitled = 0, used = 0, scheduled = 0, pendingDays = 0, taken = 0;
        foreach (var e in entitlements)
        {
            entitled += e.NoOfDays;
            used += e.DaysUsed;
        }
        foreach (var l in links)
        {
            if (l.Status == LeaveStatuses.Approved)
            {
                scheduled += l.LengthDays ?? 0m;
            }
            if (l.Status != null && pending.Contains((int?)l.Status))
            {
                pendingDays += l.LengthDays ?? 0m;
            }
            if (l.Status == LeaveStatuses.Taken)
            {
                taken += l.LeaveLength ?? 0m;
            }
        }

        var startPeriod = await GetLeavePeriodAsync(asAt, ct);
        var endPeriod = date != null ? await GetLeavePeriodAsync(date.Value, ct) : null;
        var limits = LeaveBalanceMath.DateLimits(startPeriod, endPeriod);
        if (limits != null)
        {
            var (start, end) = limits.Value;
            var leaves = await _db.Leaves.AsNoTracking()
                .Where(l => l.EmpNumber == empNumber && l.LeaveTypeId == type && l.Status != LeaveStatuses.Rejected && l.Status != LeaveStatuses.Cancelled
                    && l.Date >= start && l.Date <= end && !_db.LeaveLeaveEntitlements.Any(x => x.LeaveId == l.Id))
                .Select(l => new { l.Status, l.LengthDays }).ToListAsync(ct);
            foreach (var l in leaves)
            {
                var length = l.LengthDays ?? 0m;
                used += length;
                if (l.Status == LeaveStatuses.Approved)
                {
                    scheduled += length;
                }
                if (l.Status != null && pending.Contains((int?)l.Status))
                {
                    pendingDays += length;
                }
                if (l.Status == LeaveStatuses.Taken)
                {
                    taken += length;
                }
            }
        }
        var includePending = await _config.IncludePendingLeaveInBalanceAsync(ct);
        return new LeaveBalanceResult(entitled, used, scheduled, pendingDays, taken, LeaveBalanceMath.Balance(entitled, scheduled, taken, pendingDays, includePending), asAt, date);
    }
}

/// <summary>LeavePeriodService::LEAVE_PERIOD_STATUS_*.</summary>
public static class LeavePeriodStatuses
{
    public const int Forced = 1;
    public const int NotForced = 2;
    public const int NotApplicable = 3;
}

/// <summary>
/// FIFOEntitlementConsumptionStrategyDao::handleLeavePeriodChange: when the start of the leave period changes, the entitlements of the current
/// period are cut to end before the new period begins, and the entitlements of later periods that started on the old start day move to the new one.
/// </summary>
public sealed class FifoLeavePeriodChangeHandler : ILeavePeriodChangeHandler
{
    private readonly OhrmDbContext _db;
    private readonly TimeProvider _clock;

    public FifoLeavePeriodChangeHandler(OhrmDbContext db, TimeProvider? clock = null)
    {
        _db = db;
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>The new end date of the entitlements of the current period.</summary>
    public static DateTime NewEndDateForCurrentPeriod(DateTime currentPeriodStart, int newMonth, int newDay)
    {
        if (currentPeriodStart.Month == 1 && currentPeriodStart.Day == 1 && newMonth == 1 && newDay == 1)
        {
            return new DateTime(currentPeriodStart.Year, 12, 31);
        }
        // setDate(year + 1, month, day) then minus one day; PHP overflows days that do not exist (not possible here, the day is validated).
        return new DateTime(currentPeriodStart.Year + 1, newMonth, 1).AddDays(newDay - 1).AddDays(-1);
    }

    public async Task HandleLeavePeriodChangeAsync(LeavePeriod leavePeriodForToday, int oldStartMonth, int oldStartDay, int newStartMonth, int newStartDay, CancellationToken ct)
    {
        var newEnd = NewEndDateForCurrentPeriod(leavePeriodForToday.StartDate, newStartMonth, newStartDay);
        var start = leavePeriodForToday.StartDate;
        var end = leavePeriodForToday.EndDate;

        var current = await _db.LeaveEntitlements.Where(e => !e.Deleted && e.FromDate == start && e.ToDate == end).ToListAsync(ct);
        foreach (var e in current)
        {
            e.ToDate = newEnd;
        }
        var future = await _db.LeaveEntitlements.Where(e => !e.Deleted && e.FromDate > end).ToListAsync(ct);
        foreach (var e in future)
        {
            if (e.FromDate.Month == oldStartMonth && e.FromDate.Day == oldStartDay)
            {
                var from = new DateTime(e.FromDate.Year, newStartMonth, newStartDay);
                e.FromDate = from;
                e.ToDate = LeavePeriodCalculator.PhpAddYear(from).AddDays(-1);
            }
        }
        await _db.SaveChangesAsync(ct);
    }
}
