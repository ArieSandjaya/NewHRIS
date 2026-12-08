using Ohrm.Core.Leave;
using Xunit;

namespace Ohrm.Core.Tests;

public class LeaveRequestParamsTests
{
    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static Dictionary<string, string[]> Check(LeaveRequestInput i) => LeaveRequestParams.Validate(i, D(i.FromDate!), D(i.ToDate!));

    private static LeaveRequestInput Req(string from, string to, DurationInput? duration = null, DurationInput? end = null, string? option = null) =>
        new LeaveRequestInput(1, from, to, null, duration, end, option);

    [Fact]
    public void A_single_day_without_duration_is_valid_and_defaults_to_a_full_day()
    {
        var input = Req("2026-12-07", "2026-12-07");
        Assert.Empty(Check(input));
        var p = LeaveRequestParams.Build(5, input, D("2026-12-07"), D("2026-12-07"));
        Assert.Equal(LeaveDuration.FullDay, p.SingleDayDuration!.Type);
        Assert.Equal(LeaveParameter.PartialNone, p.MultiDayPartialOption);
    }

    [Fact]
    public void A_single_day_cannot_have_a_partial_option()
    {
        Assert.Contains("partialOption", Check(Req("2026-12-07", "2026-12-07", option: "all")).Keys);
    }

    [Fact]
    public void A_single_day_with_a_half_day_or_specified_time_is_valid()
    {
        Assert.Empty(Check(Req("2026-12-07", "2026-12-07", new DurationInput(LeaveDuration.HalfDayMorning, null, null))));
        Assert.Empty(Check(Req("2026-12-07", "2026-12-07", new DurationInput(LeaveDuration.SpecifyTime, "10:00", "12:30"))));
        Assert.Contains("duration", Check(Req("2026-12-07", "2026-12-07", new DurationInput(LeaveDuration.SpecifyTime, "12:30", "10:00"))).Keys);
        Assert.Contains("duration", Check(Req("2026-12-07", "2026-12-07", new DurationInput(LeaveDuration.SpecifyTime, "10:00", null))).Keys);
        Assert.Contains("duration", Check(Req("2026-12-07", "2026-12-07", new DurationInput("quarter_day", null, null))).Keys);
    }

    [Fact]
    public void A_range_without_partial_option_needs_no_duration()
    {
        Assert.Empty(Check(Req("2026-12-07", "2026-12-09")));
        Assert.Empty(Check(Req("2026-12-07", "2026-12-09", option: "none")));
    }

    [Fact]
    public void A_partial_option_needs_a_duration_that_is_not_a_full_day()
    {
        Assert.Contains("duration", Check(Req("2026-12-07", "2026-12-09", option: "all")).Keys);
        Assert.Contains("duration", Check(Req("2026-12-07", "2026-12-09", new DurationInput(LeaveDuration.FullDay, null, null), option: "start")).Keys);
        Assert.Empty(Check(Req("2026-12-07", "2026-12-09", new DurationInput(LeaveDuration.HalfDayMorning, null, null), option: "start")));
    }

    [Fact]
    public void End_duration_is_only_allowed_with_start_end_and_must_be_a_partial_day()
    {
        var half = new DurationInput(LeaveDuration.HalfDayMorning, null, null);
        var end = new DurationInput(LeaveDuration.HalfDayAfternoon, null, null);
        Assert.Empty(Check(Req("2026-12-07", "2026-12-09", half, end, "start_end")));
        Assert.Contains("endDuration", Check(Req("2026-12-07", "2026-12-09", half, null, "start_end")).Keys);
        Assert.Contains("endDuration", Check(Req("2026-12-07", "2026-12-09", half, end, "start")).Keys);
        Assert.Contains("endDuration", Check(Req("2026-12-07", "2026-12-09", half, new DurationInput(LeaveDuration.FullDay, null, null), "start_end")).Keys);
    }

    [Fact]
    public void From_date_after_to_date_and_long_comment_are_errors()
    {
        var errors = LeaveRequestParams.Validate(new LeaveRequestInput(1, "2026-12-09", "2026-12-07", new string('x', 256), null, null, null), D("2026-12-09"), D("2026-12-07"));
        Assert.Contains("fromDate", errors.Keys);
        Assert.Contains("comment", errors.Keys);
    }

    [Fact]
    public void The_duration_of_the_body_goes_to_the_end_day_for_option_end_and_to_the_start_day_otherwise()
    {
        var half = new DurationInput(LeaveDuration.HalfDayAfternoon, null, null);
        var end = LeaveRequestParams.Build(1, Req("2026-12-07", "2026-12-09", half, null, "end"), D("2026-12-07"), D("2026-12-09"));
        Assert.Null(end.StartMultiDayDuration);
        Assert.Equal(LeaveDuration.HalfDayAfternoon, end.EndMultiDayDuration!.Type);
        var start = LeaveRequestParams.Build(1, Req("2026-12-07", "2026-12-09", half, null, "start"), D("2026-12-07"), D("2026-12-09"));
        Assert.Equal(LeaveDuration.HalfDayAfternoon, start.StartMultiDayDuration!.Type);
        Assert.Null(start.EndMultiDayDuration);
        var both = LeaveRequestParams.Build(1, Req("2026-12-07", "2026-12-09", half, new DurationInput(LeaveDuration.HalfDayMorning, null, null), "start_end"), D("2026-12-07"), D("2026-12-09"));
        Assert.Equal(LeaveDuration.HalfDayAfternoon, both.StartMultiDayDuration!.Type);
        Assert.Equal(LeaveDuration.HalfDayMorning, both.EndMultiDayDuration!.Type);
    }

    [Theory]
    [InlineData("9:30", true)]
    [InlineData("09:30:15", true)]
    [InlineData("0930", false)]
    [InlineData("25:00", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Times_are_hours_and_minutes(string? text, bool ok)
    {
        Assert.Equal(ok, LeaveRequestParams.TryParseTime(text, out _));
    }
}

public class LeaveRequestRulesTests
{
    [Theory]
    [InlineData("PENDING APPROVAL", "Pending Approval")]
    [InlineData("SCHEDULED", "Scheduled")]
    [InlineData("taken", "Taken")]
    public void Status_names_are_title_cased(string name, string expected)
    {
        Assert.Equal(expected, LeaveRequestRules.TitleCase(name));
    }

    [Fact]
    public void Action_names_are_title_cased()
    {
        Assert.Equal("Approve", LeaveRequestRules.ActionName("APPROVE"));
        Assert.Equal("Cancel", LeaveRequestRules.ActionName("CANCEL"));
    }

    [Fact]
    public void The_breakdown_sums_per_status_in_order_and_skips_weekend_and_holiday()
    {
        var leaves = new[] { (1, 1.0), (4, 0.0), (1, 0.5), (5, 0.0), (2, 1.0) };
        Assert.Equal(new[] { (1, 1.5), (2, 1.0) }, LeaveRequestRules.Breakdown(leaves).ToArray());
    }

    [Fact]
    public void The_workflow_state_of_a_deleted_leave_type_is_prefixed()
    {
        Assert.Equal("Pending Approval", LeaveRequestRules.WorkflowState("Pending Approval", false));
        Assert.Equal("LEAVE TYPE DELETED Pending Approval", LeaveRequestRules.WorkflowState("Pending Approval", true));
    }

    [Fact]
    public void Only_ess_counts_on_the_own_request()
    {
        Assert.Equal(new[] { "ESS" }, LeaveRequestRules.IncludeRoles(5, 5).ToArray());
        Assert.Empty(LeaveRequestRules.IncludeRoles(5, 6));
        Assert.Empty(LeaveRequestRules.IncludeRoles(5, null));
    }
}
