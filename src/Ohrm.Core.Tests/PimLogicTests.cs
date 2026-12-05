using Ohrm.Core.Pim;
using Xunit;

namespace Ohrm.Core.Tests;

public class ReportingHierarchyTests
{
    // 1 -> 2 -> 4, 1 -> 3, 5 -> 6   (supervisor -> subordinate)
    private static readonly (int, int)[] Edges = { (1, 2), (2, 4), (1, 3), (5, 6) };

    [Fact]
    public void Subordinates_include_indirect_ones()
    {
        Assert.Equal(new[] { 2, 3, 4 }, ReportingHierarchy.Subordinates(Edges, 1).OrderBy(x => x).ToArray());
    }

    [Fact]
    public void A_leaf_has_no_subordinates()
    {
        Assert.Empty(ReportingHierarchy.Subordinates(Edges, 4));
    }

    [Fact]
    public void Unrelated_trees_are_not_mixed()
    {
        Assert.Equal(new[] { 6 }, ReportingHierarchy.Subordinates(Edges, 5).ToArray());
    }

    [Fact]
    public void Bad_data_with_a_loop_terminates_and_does_not_list_the_root()
    {
        var loop = new[] { (1, 2), (2, 3), (3, 1) };
        Assert.Equal(new[] { 2, 3 }, ReportingHierarchy.Subordinates(loop, 1).OrderBy(x => x).ToArray());
    }

    [Theory]
    [InlineData(1, 1, true)]    // self
    [InlineData(4, 1, true)]    // 4 is below 1, so 4 cannot become 1's supervisor
    [InlineData(3, 2, false)]   // siblings are fine
    [InlineData(1, 4, false)]   // 1 is above 4 already, adding it as 4's supervisor is a plain new edge
    [InlineData(6, 5, true)]
    [InlineData(5, 6, false)]
    public void Cycle_detection(int supervisor, int subordinate, bool expected)
    {
        Assert.Equal(expected, ReportingHierarchy.WouldCreateCycle(Edges, supervisor, subordinate));
    }
}

public class EmployeeRulesTests
{
    [Fact]
    public void Next_employee_id_starts_at_0001()
    {
        Assert.Equal("0001", EmployeeRules.NextEmployeeId(Array.Empty<string?>()));
    }

    [Fact]
    public void Next_employee_id_follows_the_highest_numeric_id_and_ignores_others()
    {
        Assert.Equal("0043", EmployeeRules.NextEmployeeId(new string?[] { "0007", "0042", "EMP9", null, "", "12345678901" }));
    }

    [Fact]
    public void Next_employee_id_grows_past_four_digits()
    {
        Assert.Equal("10000", EmployeeRules.NextEmployeeId(new string?[] { "9999" }));
    }

    [Theory]
    [InlineData("2026-12-05", true)]
    [InlineData("2026-02-30", false)]
    [InlineData("05-12-2026", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Dates_must_be_yyyy_MM_dd(string? text, bool valid)
    {
        Assert.Equal(valid, EmployeeRules.TryParseDate(text, out _));
    }

    [Fact]
    public void Search_text_is_split_into_words()
    {
        Assert.Equal(new[] { "john", "smi" }, EmployeeRules.SearchWords("  john   smi "));
        Assert.Empty(EmployeeRules.SearchWords(null));
    }

    [Fact]
    public void Scope_contains_everyone_when_all_else_only_listed_ids()
    {
        Assert.True(new EmployeeScope(true, new HashSet<int>()).Contains(99));
        var scope = new EmployeeScope(false, new HashSet<int> { 1, 2 });
        Assert.True(scope.Contains(2));
        Assert.False(scope.Contains(3));
    }
}
