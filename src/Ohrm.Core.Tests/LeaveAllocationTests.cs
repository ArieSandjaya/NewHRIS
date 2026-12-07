using Ohrm.Core.Leave;
using Xunit;

namespace Ohrm.Core.Tests;

public class LeaveAllocationTests
{
    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static TimeSpan T(string s) => TimeSpan.Parse(s);

    /// <summary>Monday to Friday working, Saturday and Sunday off, 09:00-17:00; one recurring full-day holiday on 25 December and a half-day holiday on 24 December.</summary>
    private static BasicWorkSchedule Schedule(int saturday = 8)
    {
        var week = new Dictionary<DayOfWeek, int>
        {
            [DayOfWeek.Monday] = 0, [DayOfWeek.Tuesday] = 0, [DayOfWeek.Wednesday] = 0, [DayOfWeek.Thursday] = 0, [DayOfWeek.Friday] = 0,
            [DayOfWeek.Saturday] = saturday, [DayOfWeek.Sunday] = 8,
        };
        var holidays = new List<(DateTime Date, bool Recurring, int Length)> { (D("2020-12-25"), true, 0), (D("2020-12-24"), true, 4) };
        return new BasicWorkSchedule(8, T("09:00"), T("17:00"), week, holidays, 8);
    }

    private static int Apply(bool weekend, bool holiday, DateTime date) => holiday ? LeaveStatuses.Holiday : weekend ? LeaveStatuses.Weekend : LeaveStatuses.PendingApproval;

    private static LeaveParameter Single(string date, LeaveDuration duration) =>
        new LeaveParameter(1, 1, D(date), D(date), null, duration, LeaveParameter.PartialNone, null, null);

    [Fact]
    public void A_full_working_day_is_8_hours_and_1_day()
    {
        var days = LeaveAllocationRules.CreateLeaveDays(Single("2026-12-07", new LeaveDuration(LeaveDuration.FullDay)), Schedule(), Apply);
        var day = Assert.Single(days);
        Assert.Equal((0, 8.0, 1.0, LeaveStatuses.PendingApproval), (day.DurationType, day.LengthHours, day.LengthDays, day.Status));
        Assert.Equal(TimeSpan.Zero, day.StartTime);
        Assert.Equal(TimeSpan.Zero, day.EndTime);
    }

    [Fact]
    public void Half_days_take_half_of_the_shift_and_use_the_first_or_second_half()
    {
        var morning = Assert.Single(LeaveAllocationRules.CreateLeaveDays(Single("2026-12-07", new LeaveDuration(LeaveDuration.HalfDayMorning)), Schedule(), Apply));
        Assert.Equal((1, 4.0, 0.5, T("09:00"), T("13:00")), (morning.DurationType, morning.LengthHours, morning.LengthDays, morning.StartTime, morning.EndTime));
        var afternoon = Assert.Single(LeaveAllocationRules.CreateLeaveDays(Single("2026-12-07", new LeaveDuration(LeaveDuration.HalfDayAfternoon)), Schedule(), Apply));
        Assert.Equal((2, 4.0, 0.5, T("13:00"), T("17:00")), (afternoon.DurationType, afternoon.LengthHours, afternoon.LengthDays, afternoon.StartTime, afternoon.EndTime));
    }

    [Fact]
    public void A_specified_time_gives_its_own_length()
    {
        var day = Assert.Single(LeaveAllocationRules.CreateLeaveDays(Single("2026-12-07", new LeaveDuration(LeaveDuration.SpecifyTime, T("10:00"), T("12:30"))), Schedule(), Apply));
        Assert.Equal((3, 2.5, 0.3125, T("10:00"), T("12:30")), (day.DurationType, day.LengthHours, day.LengthDays, day.StartTime, day.EndTime));
    }

    [Fact]
    public void Weekend_days_inside_a_range_have_no_length_and_the_weekend_status()
    {
        var p = new LeaveParameter(1, 1, D("2026-12-11"), D("2026-12-14"), null, null, LeaveParameter.PartialNone, null, null);
        var days = LeaveAllocationRules.CreateLeaveDays(p, Schedule(), Apply);
        Assert.Equal(new[] { 1.0, 0.0, 0.0, 1.0 }, days.Select(d => d.LengthDays).ToArray());
        Assert.Equal(new[] { LeaveStatuses.PendingApproval, LeaveStatuses.Weekend, LeaveStatuses.Weekend, LeaveStatuses.PendingApproval }, days.Select(d => d.Status).ToArray());
    }

    [Fact]
    public void A_full_day_holiday_has_no_length_and_a_half_day_holiday_caps_the_leave_at_half_a_shift()
    {
        var holiday = Assert.Single(LeaveAllocationRules.CreateLeaveDays(Single("2026-12-25", new LeaveDuration(LeaveDuration.FullDay)), Schedule(), Apply));
        Assert.Equal((0.0, LeaveStatuses.Holiday), (holiday.LengthHours, holiday.Status));
        var half = Assert.Single(LeaveAllocationRules.CreateLeaveDays(Single("2026-12-24", new LeaveDuration(LeaveDuration.FullDay)), Schedule(), Apply));
        Assert.Equal((4.0, 0.5, LeaveStatuses.PendingApproval), (half.LengthHours, half.LengthDays, half.Status));
    }

    [Fact]
    public void A_half_working_saturday_caps_a_full_day_request_at_half_a_shift()
    {
        var day = Assert.Single(LeaveAllocationRules.CreateLeaveDays(Single("2026-12-12", new LeaveDuration(LeaveDuration.FullDay)), Schedule(saturday: 4), Apply));
        Assert.Equal((4.0, 0.5), (day.LengthHours, day.LengthDays));
    }

    [Fact]
    public void Partial_start_end_uses_the_start_duration_on_the_first_day_and_the_end_duration_on_the_last()
    {
        var p = new LeaveParameter(1, 1, D("2026-12-07"), D("2026-12-09"), null, null, LeaveParameter.PartialStartEnd,
            new LeaveDuration(LeaveDuration.HalfDayMorning), new LeaveDuration(LeaveDuration.HalfDayAfternoon));
        var days = LeaveAllocationRules.CreateLeaveDays(p, Schedule(), Apply);
        Assert.Equal(new[] { 0.5, 1.0, 0.5 }, days.Select(d => d.LengthDays).ToArray());
        Assert.Equal(new[] { 1, 0, 2 }, days.Select(d => d.DurationType).ToArray());
    }

    [Fact]
    public void Partial_all_applies_the_start_duration_to_every_day()
    {
        var p = new LeaveParameter(1, 1, D("2026-12-07"), D("2026-12-09"), null, null, LeaveParameter.PartialAll,
            new LeaveDuration(LeaveDuration.HalfDayMorning), null);
        Assert.All(LeaveAllocationRules.CreateLeaveDays(p, Schedule(), Apply), d => Assert.Equal(0.5, d.LengthDays));
    }

    [Theory]
    [InlineData("09:00", 4, "13:00")]
    [InlineData("09:00", 3.75, "12:45")]
    [InlineData("09:30", 4.5, "14:00")]
    [InlineData("08:00", 0, "08:00")]
    public void Hours_are_added_to_a_time_of_day(string time, double hours, string expected)
    {
        Assert.Equal(T(expected), LeaveAllocationRules.AddHours(T(time), hours));
    }

    [Theory]
    [InlineData("10:00", "12:30", 2.5)]
    [InlineData("12:30", "10:00", 2.5)]
    [InlineData("09:00", "09:20", 0.3333333333333333)]
    public void Duration_in_hours_is_absolute(string from, string to, double expected)
    {
        Assert.Equal(expected, LeaveAllocationRules.DurationInHours(T(from), T(to)), 10);
    }

    [Fact]
    public void Work_shift_length_is_exceeded_when_existing_and_new_hours_pass_the_working_day()
    {
        var half = Single("2026-12-07", new LeaveDuration(LeaveDuration.HalfDayMorning));
        Assert.Empty(LeaveAllocationRules.WorkShiftExceededDates(half, Schedule(), _ => 4));
        Assert.Equal(new[] { D("2026-12-07") }, LeaveAllocationRules.WorkShiftExceededDates(half, Schedule(), _ => 5));
        var full = Single("2026-12-07", new LeaveDuration(LeaveDuration.FullDay));
        Assert.Empty(LeaveAllocationRules.WorkShiftExceededDates(full, Schedule(), _ => 0));
        Assert.Single(LeaveAllocationRules.WorkShiftExceededDates(full, Schedule(), _ => 1));
    }

    [Fact]
    public void Weekends_and_holidays_are_skipped_when_checking_the_work_shift_length()
    {
        var p = new LeaveParameter(1, 1, D("2026-12-12"), D("2026-12-13"), null, null, LeaveParameter.PartialNone, null, null);
        Assert.Empty(LeaveAllocationRules.WorkShiftExceededDates(p, Schedule(), _ => 100));
    }

    [Fact]
    public void Overlap_windows_follow_the_partial_option()
    {
        var single = LeaveAllocationRules.OverlapWindows(Single("2026-12-07", new LeaveDuration(LeaveDuration.HalfDayMorning)), Schedule());
        Assert.Equal((T("09:00"), T("13:00"), false, (TimeSpan?)null, (TimeSpan?)null), (single.StartDayStart!.Value, single.StartDayEnd!.Value, single.AllPartialDays, single.EndDayStart, single.EndDayEnd));

        var range = new LeaveParameter(1, 1, D("2026-12-07"), D("2026-12-09"), null, null, LeaveParameter.PartialStartEnd,
            new LeaveDuration(LeaveDuration.HalfDayAfternoon), new LeaveDuration(LeaveDuration.SpecifyTime, T("10:00"), T("11:00")));
        var windows = LeaveAllocationRules.OverlapWindows(range, Schedule());
        Assert.Equal((T("13:00"), T("17:00"), false, T("10:00"), T("11:00")), (windows.StartDayStart!.Value, windows.StartDayEnd!.Value, windows.AllPartialDays, windows.EndDayStart!.Value, windows.EndDayEnd!.Value));

        var all = LeaveAllocationRules.OverlapWindows(
            new LeaveParameter(1, 1, D("2026-12-07"), D("2026-12-09"), null, null, LeaveParameter.PartialAll, new LeaveDuration(LeaveDuration.HalfDayMorning), null), Schedule());
        Assert.True(all.AllPartialDays);
    }

    [Fact]
    public void Duration_types_map_to_the_stored_ids()
    {
        Assert.Equal("full_day", LeaveDuration.DurationMap[0]);
        Assert.Equal("half_day_morning", LeaveDuration.DurationMap[1]);
        Assert.Equal("half_day_afternoon", LeaveDuration.DurationMap[2]);
        Assert.Equal("specify_time", LeaveDuration.DurationMap[3]);
        Assert.False(LeaveDuration.IsValidType("quarter_day"));
    }
}
