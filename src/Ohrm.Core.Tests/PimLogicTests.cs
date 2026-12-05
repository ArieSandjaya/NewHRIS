using Ohrm.Core.Pim;
using Xunit;

namespace Ohrm.Core.Tests;

public class EmployeeRulesTests
{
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

    [Theory]
    [InlineData(null, "onlyCurrent", true)]
    [InlineData("", "onlyCurrent", true)]
    [InlineData("1", "onlyCurrent", true)]
    [InlineData("2", "currentAndPast", true)]
    [InlineData("3", "onlyPast", true)]
    [InlineData("onlyPast", "onlyPast", true)]
    [InlineData("currentAndPast", "currentAndPast", true)]
    [InlineData("everyone", "onlyCurrent", false)]
    [InlineData("4", "onlyCurrent", false)]
    public void IncludeEmployees_accepts_names_and_keys(string? value, string expected, bool valid)
    {
        Assert.Equal(valid, EmployeeRules.TryNormalizeInclude(value, out var mode));
        if (valid)
        {
            Assert.Equal(expected, mode);
        }
    }

    [Fact]
    public void Default_sort_field_is_the_first_allowed_one_after_lastName_alias()
    {
        Assert.Contains("employee.lastName", EmployeeRules.SortFields);
        Assert.Contains("supervisor.firstName", EmployeeRules.SortFields);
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

public class WorkflowRoleNameTests
{
    [Theory]
    [InlineData("ESS", "3", "ESS User")]
    [InlineData("ESS", "0", "ESS")]
    [InlineData("HiringManager", "2", "HIRING MANAGER")]
    [InlineData("HiringManager", "3", "HiringManager")]
    [InlineData("Admin", "3", "Admin")]
    [InlineData("Supervisor", "0", "Supervisor")]
    public void Role_names_are_fixed_like_the_original(string role, string workflow, string expected)
    {
        Assert.Equal(expected, WorkflowPermissionService.StateMachineRoleName(role, workflow));
    }
}
