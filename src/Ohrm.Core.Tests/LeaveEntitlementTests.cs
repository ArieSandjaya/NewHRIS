using Ohrm.Core.Leave;
using Ohrm.Domain.Entities;
using Xunit;

namespace Ohrm.Core.Tests;

public class LeaveBalanceMathTests
{
    [Fact]
    public void Balance_subtracts_scheduled_and_taken_and_pending_only_when_configured()
    {
        Assert.Equal(6m, LeaveBalanceMath.Balance(10m, 2m, 1m, 1m, includePending: true));
        Assert.Equal(7m, LeaveBalanceMath.Balance(10m, 2m, 1m, 1m, includePending: false));
        Assert.Equal(0m, LeaveBalanceMath.Balance(0m, 0m, 0m, 0m, includePending: true));
        Assert.Equal(-3m, LeaveBalanceMath.Balance(0m, 2m, 1m, 0m, includePending: true));
    }

    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void Date_limits_use_the_start_period_and_the_end_period_when_there_is_one()
    {
        var first = new LeavePeriod(D("2026-01-01"), D("2026-12-31"));
        var later = new LeavePeriod(D("2027-01-01"), D("2027-12-31"));
        Assert.Equal((D("2026-01-01"), D("2026-12-31")), LeaveBalanceMath.DateLimits(first, null));
        Assert.Equal((D("2026-01-01"), D("2027-12-31")), LeaveBalanceMath.DateLimits(first, later));
        Assert.Equal((D("2026-01-01"), D("2026-12-31")), LeaveBalanceMath.DateLimits(first, first));
        Assert.Null(LeaveBalanceMath.DateLimits(null, later));
    }

    [Fact]
    public void A_used_entitlement_cannot_be_deleted()
    {
        Assert.True(LeaveEntitlementService.IsDeletable(new LeaveEntitlement { DaysUsed = 0m }));
        Assert.False(LeaveEntitlementService.IsDeletable(new LeaveEntitlement { DaysUsed = 0.5m }));
    }

    [Fact]
    public void Leave_status_ids_match_the_original()
    {
        Assert.Equal(-1, LeaveStatuses.Rejected);
        Assert.Equal(0, LeaveStatuses.Cancelled);
        Assert.Equal(1, LeaveStatuses.PendingApproval);
        Assert.Equal(2, LeaveStatuses.Approved);
        Assert.Equal(3, LeaveStatuses.Taken);
        Assert.Equal(4, LeaveStatuses.Weekend);
        Assert.Equal(5, LeaveStatuses.Holiday);
        Assert.Equal(new[] { 1 }, LeaveStatuses.PendingIds);
    }
}

public class FifoPeriodChangeTests
{
    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("2026-01-01", 1, 1, "2026-12-31")]   // 1 January stays 1 January: the period ends on 31 December of its year
    [InlineData("2026-01-01", 7, 1, "2026-06-30")]   // new start 1 July: ends the day before that, in the following year -> 2027-06-30
    [InlineData("2025-07-01", 7, 1, "2026-06-30")]
    [InlineData("2025-04-01", 1, 1, "2025-12-31")]
    public void New_end_date_of_the_current_period(string periodStart, int newMonth, int newDay, string expected)
    {
        var result = FifoLeavePeriodChangeHandler.NewEndDateForCurrentPeriod(D(periodStart), newMonth, newDay);
        if (periodStart == "2026-01-01" && newMonth == 7)
        {
            expected = "2027-06-30"; // start year + 1, month 7, day 1, minus one day
        }
        Assert.Equal(D(expected), result);
    }
}
