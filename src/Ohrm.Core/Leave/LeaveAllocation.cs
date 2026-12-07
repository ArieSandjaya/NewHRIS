using Microsoft.EntityFrameworkCore;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

/// <summary>The duration of a leave day (Dto/LeaveDuration); the type names are the ones of the API.</summary>
public sealed record LeaveDuration(string Type, TimeSpan? FromTime = null, TimeSpan? ToTime = null)
{
    public const string FullDay = "full_day";
    public const string HalfDayMorning = "half_day_morning";
    public const string HalfDayAfternoon = "half_day_afternoon";
    public const string SpecifyTime = "specify_time";

    /// <summary>The duration type ids stored in ohrm_leave.duration_type (Leave::DURATION_TYPE_*).</summary>
    public static readonly IReadOnlyDictionary<int, string> DurationMap = new Dictionary<int, string>
    {
        [0] = FullDay, [1] = HalfDayMorning, [2] = HalfDayAfternoon, [3] = SpecifyTime,
    };

    public bool IsFullDay => Type == FullDay;

    public bool IsHalfDay => Type == HalfDayMorning || Type == HalfDayAfternoon;

    public bool IsHalfDayMorning => Type == HalfDayMorning;

    public bool IsHalfDayAfternoon => Type == HalfDayAfternoon;

    public bool IsSpecifyTime => Type == SpecifyTime;

    public static bool IsValidType(string? type) => type is FullDay or HalfDayMorning or HalfDayAfternoon or SpecifyTime;
}

/// <summary>Dto/LeaveParameterObject: what the user asks for (a date range with the durations of its days).</summary>
public sealed record LeaveParameter(
    int EmpNumber, int LeaveTypeId, DateTime FromDate, DateTime ToDate, string? Comment,
    LeaveDuration? SingleDayDuration, string MultiDayPartialOption, LeaveDuration? StartMultiDayDuration, LeaveDuration? EndMultiDayDuration)
{
    public const string PartialNone = "none";
    public const string PartialAll = "all";
    public const string PartialStart = "start";
    public const string PartialEnd = "end";
    public const string PartialStartEnd = "start_end";

    public bool IsMultiDayLeave => FromDate != ToDate;
}

/// <summary>One leave day that results from a request (a Leave row before saving).</summary>
public sealed record LeaveDay(
    DateTime Date, int DurationType, TimeSpan StartTime, TimeSpan EndTime, double LengthHours, double LengthDays, int Status);

/// <summary>The work schedule of one employee for the days the calculation needs (WorkSchedule/BasicWorkSchedule).</summary>
public interface IWorkSchedule
{
    double WorkShiftLength { get; }

    TimeSpan ShiftStart { get; }

    TimeSpan ShiftEnd { get; }

    /// <summary>fullDay true: the day is a non-working day (8); false: it is a half working day (4).</summary>
    bool IsNonWorkingDay(DateTime day, bool fullDay);

    /// <summary>HolidayService::isHalfDay: a holiday at least as long as a half day and shorter than the default shift.</summary>
    bool IsHalfDayByHoliday(DateTime day);

    bool IsHoliday(DateTime day);

    bool IsHalfDayHoliday(DateTime day);
}

/// <summary>The date and time arithmetic of AbstractLeaveAllocationService, as pure functions.</summary>
public static class LeaveAllocationRules
{
    /// <summary>addHoursDuration: hours added to a time of day, to the minute (rounded like PHP's round()).</summary>
    public static TimeSpan AddHours(TimeSpan time, double hoursToAdd)
    {
        var timeInMinutes = (int)time.TotalHours * 60 + time.Minutes;
        var newMinutes = timeInMinutes + 60 * hoursToAdd;
        var hoursPart = (int)Math.Floor(newMinutes / 60);
        var minutesPart = (int)(Math.Round(newMinutes, MidpointRounding.AwayFromZero) % 60);
        return new TimeSpan(hoursPart, minutesPart, 0);
    }

    /// <summary>dateDiffInHours: the absolute difference in hours, whole minutes only (days * 24 + hours + minutes / 60).</summary>
    public static double DurationInHours(TimeSpan from, TimeSpan to)
    {
        var minutes = (int)Math.Floor(Math.Abs((to - from).TotalMinutes));
        return minutes / 60 + (minutes % 60) / 60.0;
    }

    /// <summary>dateRange: every day from the start to the end, inclusive.</summary>
    public static List<DateTime> DateRange(DateTime from, DateTime to)
    {
        var list = new List<DateTime>();
        for (var d = from.Date; d <= to.Date; d = d.AddDays(1))
        {
            list.Add(d);
        }
        return list;
    }

    /// <summary>getApplicableLeaveDuration: the duration that applies to the first, last or any other day of the request.</summary>
    public static LeaveDuration ApplicableDuration(LeaveParameter p, bool firstDay, bool lastDay)
    {
        if (!p.IsMultiDayLeave)
        {
            return p.SingleDayDuration ?? new LeaveDuration(LeaveDuration.FullDay);
        }
        var option = p.MultiDayPartialOption;
        if (option == LeaveParameter.PartialAll
            || (firstDay && (option == LeaveParameter.PartialStart || option == LeaveParameter.PartialStartEnd)))
        {
            return p.StartMultiDayDuration ?? new LeaveDuration(LeaveDuration.FullDay);
        }
        if (lastDay && (option == LeaveParameter.PartialEnd || option == LeaveParameter.PartialStartEnd))
        {
            return p.EndMultiDayDuration ?? new LeaveDuration(LeaveDuration.FullDay);
        }
        return new LeaveDuration(LeaveDuration.FullDay);
    }

    /// <summary>isHalfDay of the allocation service: a half-day holiday or a half working day.</summary>
    public static bool IsHalfDay(IWorkSchedule schedule, DateTime day) => schedule.IsHalfDayByHoliday(day) || schedule.IsNonWorkingDay(day, false);

    /// <summary>updateLeaveDurationParameters: the stored duration type, times, hours and days of one leave day.</summary>
    public static LeaveDay Describe(
        DateTime date, LeaveDuration duration, IWorkSchedule schedule, bool isNonWorkingDay, bool isHoliday, bool isHalfDay, bool isHalfDayHoliday, int status)
    {
        var shift = schedule.WorkShiftLength;
        var midDay = AddHours(schedule.ShiftStart, shift / 2);
        int durationType;
        TimeSpan start, end;
        switch (duration.Type)
        {
            case LeaveDuration.HalfDayMorning:
                durationType = 1;
                start = schedule.ShiftStart;
                end = midDay;
                break;
            case LeaveDuration.HalfDayAfternoon:
                durationType = 2;
                start = midDay;
                end = schedule.ShiftEnd;
                break;
            case LeaveDuration.SpecifyTime:
                durationType = 3;
                start = duration.FromTime ?? TimeSpan.Zero;
                end = duration.ToTime ?? TimeSpan.Zero;
                break;
            default:
                durationType = 0;
                start = TimeSpan.Zero; // kept at 00:00 for backwards compatibility
                end = TimeSpan.Zero;
                break;
        }

        double hours;
        if (isNonWorkingDay || isHoliday)
        {
            hours = 0;
        }
        else if (isHalfDay || isHalfDayHoliday)
        {
            hours = duration.IsFullDay ? shift : duration.IsHalfDay ? shift / 2 : DurationInHours(duration.FromTime ?? TimeSpan.Zero, duration.ToTime ?? TimeSpan.Zero);
            var halfDayHours = shift / 2;
            if (hours > halfDayHours)
            {
                hours = halfDayHours;
            }
        }
        else
        {
            hours = duration.IsFullDay ? shift : duration.IsHalfDay ? shift / 2 : DurationInHours(duration.FromTime ?? TimeSpan.Zero, duration.ToTime ?? TimeSpan.Zero);
        }
        return new LeaveDay(date, durationType, start, end, hours, hours / shift, status);
    }

    /// <summary>
    /// createLeaveObjectListForAppliedRange: one leave day per date of the range. <paramref name="statusOf"/> (isWeekend, isHoliday, date) gives the
    /// status, because the apply service lets a holiday override a weekend while the assign service lets the weekend win.
    /// </summary>
    public static List<LeaveDay> CreateLeaveDays(LeaveParameter p, IWorkSchedule schedule, Func<bool, bool, DateTime, int> statusOf)
    {
        var result = new List<LeaveDay>();
        var firstDay = true;
        foreach (var date in DateRange(p.FromDate, p.ToDate))
        {
            var isWeekend = schedule.IsNonWorkingDay(date, true);
            var isHoliday = schedule.IsHoliday(date);
            var isHalfDay = IsHalfDay(schedule, date);
            var isHalfDayHoliday = schedule.IsHalfDayHoliday(date);
            var lastDay = date == p.ToDate.Date;
            var duration = ApplicableDuration(p, firstDay, lastDay);
            firstDay = false;
            var status = statusOf(isWeekend, isHoliday, date);
            result.Add(Describe(date, duration, schedule, isWeekend, isHoliday, isHalfDay, isHalfDayHoliday, status));
        }
        return result;
    }

    /// <summary>
    /// isWorkShiftLengthExceeded: the dates (weekends and holidays skipped) on which the hours already taken plus the hours asked for are
    /// more than the length of the working day (half of the shift on half days).
    /// </summary>
    public static List<DateTime> WorkShiftExceededDates(LeaveParameter p, IWorkSchedule schedule, Func<DateTime, double> existingHours)
    {
        var exceeded = new List<DateTime>();
        var shift = schedule.WorkShiftLength;
        var firstDay = true;
        foreach (var date in DateRange(p.FromDate, p.ToDate))
        {
            var existing = existingHours(date);
            var lastDay = date == p.ToDate.Date;
            var duration = ApplicableDuration(p, firstDay, lastDay);
            firstDay = false;
            var workingDayLength = shift;
            if (schedule.IsHoliday(date) || schedule.IsNonWorkingDay(date, true))
            {
                continue;
            }
            if (IsHalfDay(schedule, date))
            {
                workingDayLength = shift / 2;
            }
            var leaveHours = duration.IsFullDay ? workingDayLength
                : duration.IsHalfDay ? shift / 2
                : duration.IsSpecifyTime ? DurationInHours(duration.FromTime ?? TimeSpan.Zero, duration.ToTime ?? TimeSpan.Zero)
                : 0;
            if (existing + leaveHours > workingDayLength)
            {
                exceeded.Add(date);
            }
        }
        return exceeded;
    }

    /// <summary>
    /// The time windows of the first and last day that getOverlappingLeave needs (getOverlapLeaves): a half day is the first or second half
    /// of the shift, and a specified time is used as given. allPartialDays is true when the first-day duration applies to every day.
    /// </summary>
    public static (TimeSpan? StartDayStart, TimeSpan? StartDayEnd, bool AllPartialDays, TimeSpan? EndDayStart, TimeSpan? EndDayEnd) OverlapWindows(LeaveParameter p, IWorkSchedule schedule)
    {
        LeaveDuration? startDuration = null, endDuration = null;
        var allPartialDays = false;
        if (p.IsMultiDayLeave)
        {
            switch (p.MultiDayPartialOption)
            {
                case LeaveParameter.PartialAll:
                    allPartialDays = true;
                    startDuration = p.StartMultiDayDuration;
                    break;
                case LeaveParameter.PartialStart:
                    startDuration = p.StartMultiDayDuration;
                    break;
                case LeaveParameter.PartialEnd:
                    endDuration = p.EndMultiDayDuration;
                    break;
                case LeaveParameter.PartialStartEnd:
                    startDuration = p.StartMultiDayDuration;
                    endDuration = p.EndMultiDayDuration;
                    break;
            }
        }
        else
        {
            startDuration = p.SingleDayDuration;
        }
        var midDay = AddHours(schedule.ShiftStart, schedule.WorkShiftLength / 2);
        (TimeSpan? S, TimeSpan? E) Window(LeaveDuration? d)
        {
            if (d == null)
            {
                return (null, null);
            }
            if (d.IsHalfDayMorning)
            {
                return (schedule.ShiftStart, midDay);
            }
            if (d.IsHalfDayAfternoon)
            {
                return (midDay, schedule.ShiftEnd);
            }
            return d.IsSpecifyTime ? (d.FromTime, d.ToTime) : (null, null);
        }
        var (ss, se) = Window(startDuration);
        var (es, ee) = Window(endDuration);
        return (ss, se, allPartialDays, es, ee);
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// The work schedule of an employee, following WorkScheduleService + WorkSchedule/BasicWorkSchedule: the work shift length and times come from
// the employee's work shift, or from the default shift of the configuration; non-working days from the work week; holidays from the holiday
// calendar (recurring ones match on month and day). The holiday data of the requested range is read once.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class WorkScheduleService
{
    public const string KeyDefaultStart = "admin.default_workshift_start_time";
    public const string KeyDefaultEnd = "admin.default_workshift_end_time";

    private readonly OhrmDbContext _db;

    public WorkScheduleService(OhrmDbContext db)
    {
        _db = db;
    }

    private async Task<(TimeSpan Start, TimeSpan End)> DefaultShiftAsync(CancellationToken ct)
    {
        var start = (await _db.Configs.AsNoTracking().FirstOrDefaultAsync(c => c.Name == KeyDefaultStart, ct))?.Value;
        var end = (await _db.Configs.AsNoTracking().FirstOrDefaultAsync(c => c.Name == KeyDefaultEnd, ct))?.Value;
        if (!WorkShiftTimes.TryParse(start, out var s) || !WorkShiftTimes.TryParse(end, out var e))
        {
            throw new InvalidOperationException("The default work shift times are not configured.");
        }
        return (s, e);
    }

    /// <summary>getWorkSchedule for the days between <paramref name="from"/> and <paramref name="to"/>.</summary>
    public async Task<IWorkSchedule> GetAsync(int empNumber, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var (defaultStart, defaultEnd) = await DefaultShiftAsync(ct);
        var defaultLength = LeaveAllocationRules.DurationInHours(defaultStart, defaultEnd);
        var shift = await _db.EmployeeWorkShifts.AsNoTracking().Include(e => e.WorkShift).Where(e => e.EmpNumber == empNumber).FirstOrDefaultAsync(ct);
        double length = shift != null ? (double)shift.WorkShift.HoursPerDay : defaultLength;
        var start = shift?.WorkShift.StartTime ?? defaultStart;
        var end = shift?.WorkShift.EndTime ?? defaultEnd;

        var workWeek = await _db.WorkWeeks.AsNoTracking().FirstOrDefaultAsync(w => w.Id == WorkWeekService.DefaultId, ct)
            ?? throw new InvalidOperationException("The work week is not configured.");
        var days = new Dictionary<DayOfWeek, int>
        {
            [DayOfWeek.Monday] = (int)workWeek.Monday, [DayOfWeek.Tuesday] = (int)workWeek.Tuesday, [DayOfWeek.Wednesday] = (int)workWeek.Wednesday,
            [DayOfWeek.Thursday] = (int)workWeek.Thursday, [DayOfWeek.Friday] = (int)workWeek.Friday, [DayOfWeek.Saturday] = (int)workWeek.Saturday,
            [DayOfWeek.Sunday] = (int)workWeek.Sunday,
        };
        var from0 = from.Date;
        var to0 = to.Date;
        var holidays = await _db.Holidays.AsNoTracking().Where(h => h.Recurring == true || (h.Date >= from0 && h.Date <= to0)).OrderBy(h => h.Id).ToListAsync(ct);
        return new BasicWorkSchedule(length, start, end, days, holidays.Select(h => (h.Date ?? default, h.Recurring == true, (int)(h.Length ?? 0))).ToList(), defaultLength);
    }
}

/// <summary>The schedule built by <see cref="WorkScheduleService"/>.</summary>
public sealed class BasicWorkSchedule : IWorkSchedule
{
    private readonly IReadOnlyDictionary<DayOfWeek, int> _workWeek;
    private readonly IReadOnlyList<(DateTime Date, bool Recurring, int Length)> _holidays;
    private readonly double _defaultShiftLength;

    public BasicWorkSchedule(
        double workShiftLength, TimeSpan start, TimeSpan end, IReadOnlyDictionary<DayOfWeek, int> workWeek,
        IReadOnlyList<(DateTime Date, bool Recurring, int Length)> holidays, double defaultShiftLength)
    {
        WorkShiftLength = workShiftLength;
        ShiftStart = start;
        ShiftEnd = end;
        _workWeek = workWeek;
        _holidays = holidays;
        _defaultShiftLength = defaultShiftLength;
    }

    public double WorkShiftLength { get; }

    public TimeSpan ShiftStart { get; }

    public TimeSpan ShiftEnd { get; }

    public bool IsNonWorkingDay(DateTime day, bool fullDay)
    {
        var length = _workWeek[day.DayOfWeek];
        return fullDay ? length == WorkWeekService.NonWorkingDay : length == WorkWeekService.HalfDay;
    }

    /// <summary>getHolidayByDate: a recurring holiday on the same month and day, or a holiday on that date (the first one found).</summary>
    private (DateTime Date, bool Recurring, int Length)? HolidayOn(DateTime day)
    {
        foreach (var h in _holidays)
        {
            if ((h.Recurring && h.Date.Month == day.Month && h.Date.Day == day.Day) || h.Date.Date == day.Date)
            {
                return h;
            }
        }
        return null;
    }

    public bool IsHoliday(DateTime day) => HolidayOn(day) is { } h && h.Length == HolidayRules.FullDay;

    public bool IsHalfDayByHoliday(DateTime day) => HolidayOn(day) is { } h && h.Length >= WorkWeekService.HalfDay && h.Length < _defaultShiftLength;

    public bool IsHalfDayHoliday(DateTime day) => HolidayOn(day) is { } h && h.Length == HolidayRules.HalfDay;
}

// Add this helper class to parse work shift times from string to TimeSpan
internal static class WorkShiftTimes
{
    public static bool TryParse(string? value, out TimeSpan result)
    {
        if (TimeSpan.TryParse(value, out result))
        {
            return true;
        }
        // Accept "HH:mm" format as fallback
        if (!string.IsNullOrEmpty(value))
        {
            var parts = value.Split(':');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out var hours) &&
                int.TryParse(parts[1], out var minutes))
            {
                result = new TimeSpan(hours, minutes, 0);
                return true;
            }
        }
        result = default;
        return false;
    }
}
