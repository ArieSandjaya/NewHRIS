using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;
using LeaveRow = Ohrm.Domain.Entities.Leave;

namespace Ohrm.Core.Leave;

/// <summary>An entitlement as the allocation sees it (days are floats like in PHP; DaysUsed changes while allocating).</summary>
public sealed class EntitlementState
{
    public EntitlementState(uint id, double noOfDays, double daysUsed, DateTime fromDate, DateTime toDate)
    {
        Id = id;
        NoOfDays = noOfDays;
        DaysUsed = daysUsed;
        FromDate = fromDate;
        ToDate = toDate;
    }

    public uint Id { get; }

    public double NoOfDays { get; }

    public double DaysUsed { get; set; }

    public DateTime FromDate { get; }

    public DateTime ToDate { get; }

    public double AvailableDays => NoOfDays - DaysUsed;

    public bool WithinPeriod(DateTime date) => date >= FromDate && date <= ToDate;
}

/// <summary>A leave day to allocate: an existing leave (with an id) or a day of a new request (no id).</summary>
public sealed record LeaveDateItem(int? Id, DateTime Date, double LengthDays);

/// <summary>CurrentAndChangeEntitlement: days per entitlement for the new leave days (by date) and for existing leave days (by id).</summary>
public sealed class CurrentAndChange
{
    public Dictionary<string, Dictionary<uint, double>> Current { get; } = new();

    public Dictionary<int, Dictionary<uint, double>> Change { get; } = new();

    public static string DateKey(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

/// <summary>
/// The first-in-first-out allocation of the original (FIFOEntitlementConsumptionStrategy::handleLeaveCreate and handleLeaveCancel use the
/// same loop): entitlements are taken in the order given (by start date), the leave days in date order; every leave day takes what is
/// left of the current entitlement and continues in the next one. A leave day before the entitlement starts is left without entitlement.
/// </summary>
public static class FifoConsumption
{
    public static (bool EntitlementsOk, CurrentAndChange Result) Allocate(IList<EntitlementState> entitlementList, IList<LeaveDateItem> leaveDateList)
    {
        var result = new CurrentAndChange();
        var entitlements = new Queue<EntitlementState>(entitlementList);
        var leaveDates = new Queue<LeaveDateItem>(leaveDateList);
        var getNextDate = true;
        var entitlementsOk = false;
        LeaveDateItem? leaveDate = null;
        double leaveLength = 0;
        var leaveWithoutEntitlement = new List<LeaveDateItem>();

        var entitlement = entitlements.Count > 0 ? entitlements.Dequeue() : null;
        double availableDays = entitlement?.AvailableDays ?? 0;
        while (entitlement != null)
        {
            if (availableDays > 0)
            {
                if (getNextDate)
                {
                    if (leaveDates.Count == 0)
                    {
                        entitlementsOk = leaveWithoutEntitlement.Count == 0;
                        leaveLength = 0;
                        break;
                    }
                    leaveDate = leaveDates.Dequeue();
                    leaveLength = leaveDate.LengthDays;
                    getNextDate = false;
                }
                if (leaveLength <= 0)
                {
                    getNextDate = true;
                }
                else if (!entitlement.WithinPeriod(leaveDate!.Date))
                {
                    if (leaveDate.Date < entitlement.FromDate)
                    {
                        getNextDate = true;
                        leaveWithoutEntitlement.Add(leaveDate);
                    }
                    else if (leaveDate.Date > entitlement.ToDate)
                    {
                        availableDays = 0;
                    }
                }
                else if (leaveLength <= availableDays)
                {
                    entitlement.DaysUsed += leaveLength;
                    availableDays -= leaveLength;
                    Record(result, leaveDate, entitlement.Id, leaveLength);
                    getNextDate = true;
                }
                else
                {
                    entitlement.DaysUsed = entitlement.NoOfDays;
                    leaveLength -= availableDays;
                    Record(result, leaveDate, entitlement.Id, availableDays);
                    availableDays = 0;
                    getNextDate = false;
                }
            }
            else
            {
                entitlement = entitlements.Count > 0 ? entitlements.Dequeue() : null;
                if (entitlement == null)
                {
                    if (leaveDates.Count == 0 && leaveWithoutEntitlement.Count == 0 && getNextDate)
                    {
                        entitlementsOk = true;
                    }
                }
                else
                {
                    availableDays = entitlement.AvailableDays;
                }
            }
        }
        return (entitlementsOk, result);
    }

    /// <summary>
    /// The result rule of handleLeaveCreate: null unless the days fit the entitlements and something is allocated, or <paramref name="allowNoEntitlements"/> is set.
    /// <paramref name="entitlementsOk"/> starts true and stays true when no entitlement search was needed (no leave day has a length).
    /// </summary>
    public static CurrentAndChange? ForCreate(IList<EntitlementState> entitlements, IList<LeaveDateItem> leaveDates, bool allowNoEntitlements)
    {
        var hasLength = leaveDates.Any(d => d.LengthDays > 0);
        var ok = true;
        var result = new CurrentAndChange();
        if (hasLength)
        {
            (ok, result) = Allocate(entitlements, leaveDates);
        }
        return allowNoEntitlements || (ok && (result.Change.Count > 0 || result.Current.Count > 0)) ? result : null;
    }

    private static void Record(CurrentAndChange result, LeaveDateItem leaveDate, uint entitlementId, double days)
    {
        if (leaveDate.Id == null)
        {
            var key = CurrentAndChange.DateKey(leaveDate.Date);
            if (!result.Current.TryGetValue(key, out var forDate))
            {
                forDate = new Dictionary<uint, double>();
                result.Current[key] = forDate;
            }
            forDate[entitlementId] = days;
        }
        else
        {
            if (!result.Change.TryGetValue(leaveDate.Id.Value, out var forLeave))
            {
                forLeave = new Dictionary<uint, double>();
                result.Change[leaveDate.Id.Value] = forLeave;
            }
            forLeave[entitlementId] = days;
        }
    }
}

public sealed class LeaveQuotaExceededException : Exception
{
    public LeaveQuotaExceededException() : base("Leave Quota will Exceed")
    {
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Using and releasing entitlements (FIFOEntitlementConsumptionStrategy handleLeaveCreate/handleLeaveCancel and LeaveRequestDao
// saveLeaveRequest/changeLeaveStatus), following OrangeHRM 5.9.1.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveConsumptionService
{
    /// <summary>LeaveRequestDao::ENTITLEMENT_BALANCE_EPSILON.</summary>
    public const double BalanceEpsilon = 0.0001;

    private readonly OhrmDbContext _db;
    private readonly LeaveEntitlementService _entitlements;

    public LeaveConsumptionService(OhrmDbContext db, LeaveEntitlementService entitlements)
    {
        _db = db;
        _entitlements = entitlements;
    }

    /// <summary>Starts a transaction unless one is already running (bulk actions wrap several changes in one); null means "someone else commits".</summary>
    private async Task<IDbContextTransaction?> BeginAsync(CancellationToken ct)
    {
        return _db.Database.CurrentTransaction != null ? null : await _db.Database.BeginTransactionAsync(ct);
    }

    /// <summary>
    /// handleLeaveCreate: null unless the days fit the entitlements (and something is allocated), or <paramref name="allowNoEntitlements"/> is set.
    /// Leave days without length are skipped when the date range for the entitlement search is taken.
    /// </summary>
    public async Task<CurrentAndChange?> HandleLeaveCreateAsync(int empNumber, int leaveTypeId, IReadOnlyList<LeaveDay> leaveDays, bool allowNoEntitlements = false, CancellationToken ct = default)
    {
        var items = leaveDays.Select(d => new LeaveDateItem(null, d.Date, d.LengthDays)).ToList();
        var states = new List<EntitlementState>();
        DateTime? from = null, to = null;
        foreach (var day in leaveDays)
        {
            if (day.LengthDays > 0)
            {
                from ??= day.Date;
                to = day.Date;
            }
        }
        if (from != null)
        {
            var valid = await _entitlements.GetValidLeaveEntitlementsAsync(empNumber, leaveTypeId, from.Value, to!.Value, ct);
            states = valid.Select(e => new EntitlementState(e.Id, (double)e.NoOfDays, (double)e.DaysUsed, e.FromDate, e.ToDate ?? e.FromDate)).ToList();
        }
        return FifoConsumption.ForCreate(states, items, allowNoEntitlements);
    }

    /// <summary>
    /// handleLeaveCancel: frees the days of the cancelled leave and offers them, in order, to the employee's other leave days that have no
    /// entitlement. The length used for those leave days is their whole length (not what is left), as in the original.
    /// </summary>
    public async Task<CurrentAndChange> HandleLeaveCancelAsync(LeaveRow leave, CancellationToken ct = default)
    {
        var usage = await (
            from e in _db.LeaveEntitlements.AsNoTracking()
            join l in _db.LeaveLeaveEntitlements.AsNoTracking() on e.Id equals l.EntitlementId
            where l.LeaveId == leave.Id && !e.Deleted
            group l by new { e.Id, e.NoOfDays, e.DaysUsed, e.FromDate, e.ToDate } into g
            orderby g.Key.FromDate
            select new { g.Key.Id, g.Key.NoOfDays, g.Key.DaysUsed, g.Key.FromDate, g.Key.ToDate, Length = g.Sum(x => x.LengthDays ?? 0m) }).ToListAsync(ct);
        if (usage.Count == 0)
        {
            return new CurrentAndChange();
        }
        var states = usage.Select(u =>
        {
            var used = (double)u.DaysUsed - (double)u.Length;
            return new EntitlementState(u.Id, (double)u.NoOfDays, used < 0 ? 0 : used, u.FromDate, u.ToDate ?? u.FromDate);
        }).ToList();
        var minDate = usage.Min(u => u.FromDate);
        var maxDate = usage.Max(u => u.ToDate ?? u.FromDate);
        var others = await _entitlements.GetLeaveWithoutEntitlementsAsync(new[] { leave.EmpNumber }, (int)leave.LeaveTypeId, minDate, maxDate, ct);
        var items = others.Where(l => l.Id != leave.Id).Select(l => new LeaveDateItem(l.Id, l.Date ?? default, (double)l.LengthDays)).ToList();
        return FifoConsumption.Allocate(states, items).Result;
    }

    /// <summary>
    /// LeaveRequestDao::saveLeaveRequest: saves the request and its leave days, links each day to the entitlements chosen, and raises the
    /// entitlement's days_used; the entitlement is re-checked and a day that would pass the total (by more than 0.0001) fails with
    /// "Leave Quota will Exceed". Changes for existing leave days replace their entitlement links.
    /// </summary>
    public async Task<LeaveRequest> SaveLeaveRequestAsync(LeaveRequest request, IReadOnlyList<LeaveDay> days, CurrentAndChange entitlements, CancellationToken ct = default)
    {
        var tx = await BeginAsync(ct);
        try
        {
            _db.LeaveRequests.Add(request);
            var created = new List<(LeaveRow Leave, LeaveDay Day)>();
            foreach (var day in days)
            {
                var leave = new LeaveRow
                {
                    Date = day.Date, DurationType = day.DurationType, StartTime = day.StartTime, EndTime = day.EndTime,
                    LengthHours = (decimal)day.LengthHours, LengthDays = (decimal)day.LengthDays, Status = (short)day.Status,
                    LeaveRequest = request, LeaveTypeId = request.LeaveTypeId, EmpNumber = request.EmpNumber,
                };
                _db.Leaves.Add(leave);
                created.Add((leave, day));
            }
            await _db.SaveChangesAsync(ct);

            var locked = new Dictionary<uint, LeaveEntitlement?>();
            foreach (var (leave, day) in created)
            {
                if (!entitlements.Current.TryGetValue(CurrentAndChange.DateKey(day.Date), out var forDate))
                {
                    continue;
                }
                foreach (var (entitlementId, length) in forDate)
                {
                    _db.LeaveLeaveEntitlements.Add(new LeaveLeaveEntitlement { LeaveId = leave.Id, EntitlementId = entitlementId, LengthDays = (decimal)length });
                    if (!locked.TryGetValue(entitlementId, out var entitlement))
                    {
                        entitlement = await _db.LeaveEntitlements.FirstOrDefaultAsync(e => e.Id == entitlementId, ct);
                        locked[entitlementId] = entitlement;
                    }
                    if (entitlement != null)
                    {
                        var updated = (double)entitlement.DaysUsed + length;
                        if (updated - (double)entitlement.NoOfDays > BalanceEpsilon)
                        {
                            throw new LeaveQuotaExceededException();
                        }
                        entitlement.DaysUsed = (decimal)updated;
                    }
                }
            }
            await _db.SaveChangesAsync(ct);

            foreach (var (leaveId, change) in entitlements.Change)
            {
                var old = await _db.LeaveLeaveEntitlements.Where(l => l.LeaveId == leaveId).ToListAsync(ct);
                _db.LeaveLeaveEntitlements.RemoveRange(old);
                foreach (var (entitlementId, length) in change)
                {
                    _db.LeaveLeaveEntitlements.Add(new LeaveLeaveEntitlement { LeaveId = leaveId, EntitlementId = entitlementId, LengthDays = (decimal)length });
                }
                await _db.SaveChangesAsync(ct);
            }
            if (tx != null)
            {
                await tx.CommitAsync(ct);
            }
            return request;
        }
        catch
        {
            if (tx != null)
            {
                await tx.RollbackAsync(ct);
            }
            throw;
        }
        finally
        {
            tx?.Dispose();
        }
    }

    /// <summary>
    /// LeaveRequestDao::changeLeaveStatus: with <paramref name="removeLinkedEntitlements"/> the days the leave used are given back and its links
    /// removed; then the leave is saved and the changes of other leave days are applied (days_used raised, links added or increased).
    /// </summary>
    public async Task ChangeLeaveStatusAsync(LeaveRow leave, CurrentAndChange? entitlementChanges, bool removeLinkedEntitlements, CancellationToken ct = default)
    {
        var tx = await BeginAsync(ct);
        try
        {
            if (removeLinkedEntitlements)
            {
                var links = await _db.LeaveLeaveEntitlements.Include(l => l.Entitlement).Where(l => l.LeaveId == leave.Id).ToListAsync(ct);
                foreach (var link in links)
                {
                    var length = link.LengthDays ?? 0m;
                    link.Entitlement.DaysUsed = link.Entitlement.DaysUsed < length ? 0m : link.Entitlement.DaysUsed - length;
                }
                await _db.SaveChangesAsync(ct);
                _db.LeaveLeaveEntitlements.RemoveRange(links);
                await _db.SaveChangesAsync(ct);
            }
            _db.Leaves.Update(leave);
            await _db.SaveChangesAsync(ct);
            if (entitlementChanges is { Change.Count: > 0 })
            {
                foreach (var (leaveId, change) in entitlementChanges.Change)
                {
                    foreach (var (entitlementId, length) in change)
                    {
                        var entitlement = await _db.LeaveEntitlements.FirstOrDefaultAsync(e => e.Id == entitlementId, ct);
                        if (entitlement != null)
                        {
                            entitlement.DaysUsed += (decimal)length;
                        }
                        var link = await _db.LeaveLeaveEntitlements.FirstOrDefaultAsync(l => l.LeaveId == leaveId && l.EntitlementId == entitlementId, ct);
                        if (link == null)
                        {
                            _db.LeaveLeaveEntitlements.Add(new LeaveLeaveEntitlement { LeaveId = leaveId, EntitlementId = entitlementId, LengthDays = (decimal)length });
                        }
                        else
                        {
                            link.LengthDays = (link.LengthDays ?? 0m) + (decimal)length;
                        }
                    }
                    await _db.SaveChangesAsync(ct);
                }
            }
            if (tx != null)
            {
                await tx.CommitAsync(ct);
            }
        }
        catch
        {
            if (tx != null)
            {
                await tx.RollbackAsync(ct);
            }
            throw;
        }
        finally
        {
            tx?.Dispose();
        }
    }
}
