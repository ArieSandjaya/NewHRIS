using Microsoft.EntityFrameworkCore;
using Ohrm.Domain;
using Ohrm.Domain.Entities;
using LeaveRow = Ohrm.Domain.Entities.Leave;

namespace Ohrm.Core.Leave;

/// <summary>The overlap test of LeaveRequestDao::getOverlappingLeave, as a pure function (the SQL compares date + time strings, so a missing time never matches).</summary>
public static class LeaveOverlapRules
{
    /// <summary>fullDayExpr: the leave day has no times (stored as null/null or as 00:00:00 both).</summary>
    public static bool IsFullDay(TimeSpan? start, TimeSpan? end)
    {
        return (start == TimeSpan.Zero && end == TimeSpan.Zero) || (start == null && end == null);
    }

    private static bool Lt(TimeSpan? a, TimeSpan? b) => a != null && b != null && a < b;

    private static bool Gt(TimeSpan? a, TimeSpan? b) => a != null && b != null && a > b;

    /// <summary>
    /// True when an existing leave day (date, start, end) overlaps the requested range.
    /// A one-day request is compared with the full date and time of the leave (default window 00:00:00 to 23:59:00); a range first needs the date
    /// inside the range and then the partial-day windows of the first/last day, or of every day when <paramref name="allDaysPartial"/> is set.
    /// </summary>
    public static bool Overlaps(
        DateTime leaveDate, TimeSpan? leaveStart, TimeSpan? leaveEnd,
        DateTime requestFrom, DateTime requestTo,
        TimeSpan? startDayStart, TimeSpan? startDayEnd, bool allDaysPartial, TimeSpan? endDayStart, TimeSpan? endDayEnd)
    {
        var fullDay = IsFullDay(leaveStart, leaveEnd);
        if (requestFrom.Date == requestTo.Date)
        {
            var startT = startDayStart ?? TimeSpan.Zero;
            var endT = startDayEnd ?? new TimeSpan(23, 59, 0);
            var startDt = requestFrom.Date + startT;
            var endDt = requestTo.Date + endT;
            DateTime? ls = leaveStart == null ? null : leaveDate.Date + leaveStart.Value;
            DateTime? le = leaveEnd == null ? null : leaveDate.Date + leaveEnd.Value;
            var any =
                (ls != null && le != null && startDt <= ls && le <= endDt)
                || (ls != null && le != null && ls <= startDt && endDt <= le)
                || (ls != null && startDt < ls && ls < endDt)
                || (le != null && startDt < le && le < endDt)
                || (le != null && startDt == le && le == endDt)
                || (leaveDate.Date == requestTo.Date && fullDay);
            return any;
        }

        if (leaveDate.Date > requestTo.Date || leaveDate.Date < requestFrom.Date)
        {
            return false;
        }
        if (allDaysPartial)
        {
            return fullDay || (Lt(startDayStart, leaveEnd) && Gt(startDayEnd, leaveStart));
        }
        if (startDayStart != null && startDayEnd != null)
        {
            var ok = leaveDate.Date != requestFrom.Date || (Lt(startDayStart, leaveEnd) && Gt(startDayEnd, leaveStart)) || fullDay;
            if (!ok)
            {
                return false;
            }
        }
        if (endDayStart != null && endDayEnd != null)
        {
            var ok = leaveDate.Date != requestTo.Date || (Lt(endDayStart, leaveEnd) && Gt(endDayEnd, leaveStart)) || fullDay;
            if (!ok)
            {
                return false;
            }
        }
        return true;
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// The leave queries of LeaveRequestDao that the application and assignment services need (overlap, total duration of a day,
// leaves by date, status by name), following OrangeHRM 5.9.1.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveRequestQueries
{
    private static readonly int[] NotConsidered = { LeaveStatuses.Cancelled, LeaveStatuses.Rejected, LeaveStatuses.Weekend, LeaveStatuses.Holiday };

    private readonly OhrmDbContext _db;
    private readonly TimeProvider _clock;
    private bool _doneMarkingApprovedLeaveAsTaken;

    public LeaveRequestQueries(OhrmDbContext db, TimeProvider? clock = null)
    {
        _db = db;
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>
    /// _markApprovedLeaveAsTaken: approved leave dated before now becomes taken. The original only remembers it did this when more than one row
    /// changed (a "TODO" there), so the update may run again on later calls.
    /// </summary>
    public async Task MarkApprovedLeaveAsTakenAsync(CancellationToken ct = default)
    {
        if (_doneMarkingApprovedLeaveAsTaken)
        {
            return;
        }
        var now = _clock.GetUtcNow().UtcDateTime;
        var rows = await _db.Leaves.Where(l => l.Status == LeaveStatuses.Approved && l.Date < now).ToListAsync(ct);
        foreach (var row in rows)
        {
            row.Status = (short)LeaveStatuses.Taken;
        }
        await _db.SaveChangesAsync(ct);
        if (rows.Count > 1)
        {
            _doneMarkingApprovedLeaveAsTaken = true;
        }
    }

    /// <summary>getTotalLeaveDuration: the hours the employee already has on the date (null when none), not counting cancelled, rejected, weekend or holiday days.</summary>
    public async Task<double?> GetTotalLeaveDurationAsync(int empNumber, DateTime date, CancellationToken ct = default)
    {
        await MarkApprovedLeaveAsTakenAsync(ct);
        var day = date.Date;
        var statuses = NotConsidered.Select(s => (short?)s).ToArray();
        var hours = await _db.Leaves.AsNoTracking()
            .Where(l => l.EmpNumber == empNumber && l.Date == day && !statuses.Contains(l.Status))
            .Select(l => l.LengthHours).ToListAsync(ct);
        return hours.Count == 0 ? null : hours.Sum(h => (double)(h ?? 0m));
    }

    public async Task<List<LeaveRow>> GetOverlappingLeaveAsync(
        DateTime from, DateTime to, int empNumber, TimeSpan? startDayStart, TimeSpan? startDayEnd, bool allDaysPartial, TimeSpan? endDayStart, TimeSpan? endDayEnd, CancellationToken ct = default)
    {
        var excluded = new[] { LeaveStatuses.Cancelled, LeaveStatuses.Rejected, LeaveStatuses.Weekend, LeaveStatuses.Holiday }.Select(s => (short?)s).ToArray();
        var f = from.Date;
        var t = to.Date;
        var candidates = await _db.Leaves.AsNoTracking()
            .Where(l => l.EmpNumber == empNumber && !excluded.Contains(l.Status) && l.Date >= f && l.Date <= t)
            .ToListAsync(ct);
        return candidates.Where(l => LeaveOverlapRules.Overlaps(l.Date ?? default, l.StartTime, l.EndTime, from, to, startDayStart, startDayEnd, allDaysPartial, endDayStart, endDayEnd)).ToList();
    }

    public Task<List<LeaveRow>> GetLeavesByEmpNumberAndDatesAsync(int empNumber, IReadOnlyList<DateTime> dates, CancellationToken ct = default)
    {
        var days = dates.Select(d => d.Date).ToList();
        return _db.Leaves.AsNoTracking().Where(l => l.EmpNumber == empNumber && l.Date != null && days.Contains(l.Date.Value)).ToListAsync(ct);
    }

    /// <summary>getLeaveStatusByName: e.g. "PENDING APPROVAL" gives 1; an unknown name is an error ("Invalid status name").</summary>
    public async Task<int> GetLeaveStatusByNameAsync(string name, CancellationToken ct = default)
    {
        var row = await _db.LeaveStatuses.AsNoTracking().FirstOrDefaultAsync(s => s.Name == name, ct);
        return row == null ? throw new ArgumentException("Invalid status name") : row.Status;
    }
}
