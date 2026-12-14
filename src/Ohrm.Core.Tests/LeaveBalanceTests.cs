using Ohrm.Core.Leave;
using Xunit;

namespace Ohrm.Core.Tests;

public class LeaveBalanceBreakdownTests
{
    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static readonly LeavePeriod Period = new LeavePeriod(D("2026-01-01"), D("2026-12-31"));

    [Fact]
    public void Limits_use_the_first_and_last_day_inside_the_period()
    {
        var (asAt, end) = LeaveBalanceBreakdownRules.Limits(Period, new[] { D("2026-12-07"), D("2026-12-08"), D("2026-12-09") });
        Assert.Equal(D("2026-12-07"), asAt);
        Assert.Equal(D("2026-12-09"), end);
    }

    [Fact]
    public void A_single_day_keeps_the_end_of_the_period_as_end_date()
    {
        var (asAt, end) = LeaveBalanceBreakdownRules.Limits(Period, new[] { D("2026-12-07") });
        Assert.Equal(D("2026-12-07"), asAt);
        Assert.Equal(D("2026-12-31"), end);
    }

    [Fact]
    public void No_days_falls_back_to_the_whole_period()
    {
        var (asAt, end) = LeaveBalanceBreakdownRules.Limits(Period, Array.Empty<DateTime>());
        Assert.Equal((D("2026-01-01"), D("2026-12-31")), (asAt, end));
    }

    [Fact]
    public void The_running_balance_drops_only_for_days_with_a_length()
    {
        var days = new[] { (D("2026-12-07"), 1.0), (D("2026-12-12"), 0.0), (D("2026-12-14"), 0.5) };
        var (rows, final) = LeaveBalanceBreakdownRules.Running(5, days);
        Assert.Equal(new[] { 4.0, 4.0, 3.5 }, rows.Select(r => r.Balance).ToArray());
        Assert.Equal(3.5, final);
    }

    [Fact]
    public void A_balance_that_runs_out_ends_negative()
    {
        var (_, final) = LeaveBalanceBreakdownRules.Running(1, new[] { (D("2026-12-07"), 1.0), (D("2026-12-08"), 1.0) });
        Assert.Equal(-1.0, final);
    }
}
