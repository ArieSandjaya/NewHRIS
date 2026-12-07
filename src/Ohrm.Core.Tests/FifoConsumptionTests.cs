using Ohrm.Core.Leave;
using Xunit;

namespace Ohrm.Core.Tests;

public class FifoConsumptionTests
{
    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static EntitlementState E(uint id, double days, double used, string from, string to) => new EntitlementState(id, days, used, D(from), D(to));

    private static LeaveDateItem L(string date, double length = 1, int? id = null) => new LeaveDateItem(id, D(date), length);

    private static string Show(CurrentAndChange? r) => r == null ? "null"
        : "current[" + string.Join(";", r.Current.OrderBy(k => k.Key).Select(k => k.Key + "=" + string.Join(",", k.Value.OrderBy(v => v.Key).Select(v => v.Key + ":" + v.Value)))) + "]"
        + " change[" + string.Join(";", r.Change.OrderBy(k => k.Key).Select(k => k.Key + "=" + string.Join(",", k.Value.OrderBy(v => v.Key).Select(v => v.Key + ":" + v.Value)))) + "]";

    // ---- cases of orangehrmLeavePlugin/test/Entitlement/FIFOEntitlementConsumptionStrategyTest.php (the active ones) ----

    [Fact]
    public void Upstream_no_entitlements()
    {
        var leaves = new List<LeaveDateItem> { L("2012-09-11"), L("2012-09-12") };
        Assert.Null(FifoConsumption.ForCreate(new List<EntitlementState>(), leaves, false));
        Assert.Equal("current[] change[]", Show(FifoConsumption.ForCreate(new List<EntitlementState>(), leaves, true)));
    }

    [Fact]
    public void Upstream_one_entitlement_before_apply_and_assign()
    {
        var leaves = new List<LeaveDateItem> { L("2012-09-11"), L("2012-09-12") };
        Assert.Null(FifoConsumption.ForCreate(new List<EntitlementState> { E(1, 3, 0, "2012-09-01", "2012-09-11") }, leaves, false));
        Assert.Equal("current[2012-09-11=5:1] change[]", Show(FifoConsumption.ForCreate(new List<EntitlementState> { E(5, 3, 0, "2012-09-01", "2012-09-11") }, leaves, true)));
    }

    [Fact]
    public void Upstream_one_entitlement_after_apply_and_assign()
    {
        var leaves = new List<LeaveDateItem> { L("2012-09-11"), L("2012-09-12") };
        Assert.Null(FifoConsumption.ForCreate(new List<EntitlementState> { E(3, 4, 1, "2012-09-12", "2012-09-13") }, leaves, false));
        Assert.Equal("current[2012-09-12=3:1] change[]", Show(FifoConsumption.ForCreate(new List<EntitlementState> { E(3, 4, 1, "2012-09-12", "2012-09-13") }, leaves, true)));
    }

    [Fact]
    public void Upstream_one_entitlement_not_sufficient_apply()
    {
        var leaves = new List<LeaveDateItem> { L("2012-09-11"), L("2012-09-12"), L("2012-09-13") };
        Assert.Null(FifoConsumption.ForCreate(new List<EntitlementState> { E(6, 3, 2, "2012-09-10", "2012-09-14") }, leaves, false));
    }

    // ---- further cases worked out by hand from the algorithm ----

    [Fact]
    public void Enough_entitlement_allocates_every_day_and_is_ok()
    {
        var leaves = new List<LeaveDateItem> { L("2012-09-11"), L("2012-09-12") };
        var result = FifoConsumption.ForCreate(new List<EntitlementState> { E(1, 3, 0, "2012-09-01", "2012-09-30") }, leaves, false);
        Assert.Equal("current[2012-09-11=1:1;2012-09-12=1:1] change[]", Show(result));
    }

    [Fact]
    public void Days_continue_in_the_next_entitlement_in_order()
    {
        var entitlements = new List<EntitlementState> { E(1, 1, 0, "2012-09-01", "2012-09-30"), E(2, 2, 0, "2012-09-01", "2012-09-30") };
        var leaves = new List<LeaveDateItem> { L("2012-09-11"), L("2012-09-12"), L("2012-09-13") };
        Assert.Equal("current[2012-09-11=1:1;2012-09-12=2:1;2012-09-13=2:1] change[]", Show(FifoConsumption.ForCreate(entitlements, leaves, false)));
    }

    [Fact]
    public void A_day_can_be_split_over_two_entitlements()
    {
        var entitlements = new List<EntitlementState> { E(1, 1, 0.5, "2012-09-01", "2012-09-30"), E(2, 2, 0, "2012-09-01", "2012-09-30") };
        Assert.Equal("current[2012-09-11=1:0.5,2:0.5] change[]", Show(FifoConsumption.ForCreate(entitlements, new List<LeaveDateItem> { L("2012-09-11") }, false)));
        Assert.Equal(1.0, entitlements[0].DaysUsed);
        Assert.Equal(0.5, entitlements[1].DaysUsed);
    }

    [Fact]
    public void Days_without_length_are_skipped_and_all_zero_means_no_result()
    {
        var entitlements = new List<EntitlementState> { E(1, 3, 0, "2012-09-01", "2012-09-30") };
        Assert.Equal("current[2012-09-12=1:1] change[]", Show(FifoConsumption.ForCreate(entitlements, new List<LeaveDateItem> { L("2012-09-11", 0), L("2012-09-12") }, false)));
        Assert.Null(FifoConsumption.ForCreate(new List<EntitlementState> { E(1, 3, 0, "2012-09-01", "2012-09-30") }, new List<LeaveDateItem> { L("2012-09-11", 0) }, false));
    }

    [Fact]
    public void Existing_leave_days_are_reported_under_their_id_as_changes()
    {
        // what handleLeaveCancel does with the freed days: other leave days (with ids) take them
        var entitlements = new List<EntitlementState> { E(7, 2, 0, "2012-09-01", "2012-09-30") };
        var leaves = new List<LeaveDateItem> { L("2012-09-11", 1, 41), L("2012-09-12", 1, 42), L("2012-09-13", 1, 43) };
        var (ok, result) = FifoConsumption.Allocate(entitlements, leaves);
        Assert.False(ok);
        Assert.Equal("current[] change[41=7:1;42=7:1]", Show(result));
    }

    [Fact]
    public void Used_days_of_the_entitlement_are_raised_by_the_allocation()
    {
        var e = E(1, 3, 1, "2012-09-01", "2012-09-30");
        FifoConsumption.Allocate(new List<EntitlementState> { e }, new List<LeaveDateItem> { L("2012-09-11"), L("2012-09-12") });
        Assert.Equal(3.0, e.DaysUsed);
    }
}
