using Ohrm.Core.Workflow;
using Ohrm.Domain.Entities;
using Xunit;

namespace Ohrm.Core.Tests;

public class WorkflowConstantsTests
{
    [Fact]
    public void Workflow_ids_match_the_original_constants()
    {
        Assert.Equal("0", Flows.TimeTimesheet);
        Assert.Equal("1", Flows.Attendance);
        Assert.Equal("2", Flows.Recruitment);
        Assert.Equal("3", Flows.Employee);
        Assert.Equal("4", Flows.Leave);
        Assert.Equal("5", Flows.Review);
        Assert.Equal("6", Flows.SelfReview);
        Assert.Equal("7", Flows.Claim);
    }

    [Fact]
    public void Employee_state_follows_the_termination_record()
    {
        Assert.Equal("ACTIVE", EmployeeStates.Of(null));
        Assert.Equal("TERMINATED", EmployeeStates.Of(5));
    }
}

public class WorkflowRulesTests
{
    [Theory]
    [InlineData("ESS", "3", "ESS User")]
    [InlineData("ESS", "7", "ESS User")]
    [InlineData("ESS", "4", "ESS")]
    [InlineData("HiringManager", "2", "HIRING MANAGER")]
    [InlineData("HiringManager", "3", "HiringManager")]
    [InlineData("Admin", "3", "Admin")]
    [InlineData("Supervisor", "4", "Supervisor")]
    public void Role_names_are_fixed_like_the_original(string role, string workflow, string expected)
    {
        Assert.Equal(expected, WorkflowRules.StateMachineRoleName(role, workflow));
    }

    private static readonly string[] Roles = { "Admin", "ESS", "Supervisor" };
    private static readonly string[] None = Array.Empty<string>();

    [Fact]
    public void Without_filters_all_roles_stay()
    {
        Assert.Equal(Roles, WorkflowRules.FilterRoles(Roles, None, None, 1, null, _ => false));
    }

    [Fact]
    public void Excluded_roles_are_dropped_and_included_roles_are_kept()
    {
        Assert.Equal(new[] { "Admin", "Supervisor" }, WorkflowRules.FilterRoles(Roles, new[] { "ESS" }, None, 1, null, _ => false));
        Assert.Equal(new[] { "ESS" }, WorkflowRules.FilterRoles(Roles, None, new[] { "ESS", "HiringManager" }, 1, null, _ => false));
    }

    [Fact]
    public void With_an_employee_the_supervisor_role_needs_a_direct_subordinate_and_ess_needs_the_own_record()
    {
        // own employee 1, target 2 which is a subordinate
        Assert.Equal(new[] { "Admin", "Supervisor" }, WorkflowRules.FilterRoles(Roles, None, None, 1, 2, n => n == 2));
        // target 3 is nobody's: only Admin applies
        Assert.Equal(new[] { "Admin" }, WorkflowRules.FilterRoles(Roles, None, None, 1, 3, n => n == 2));
        // target is the user's own record: ESS applies as well
        Assert.Equal(new[] { "Admin", "ESS" }, WorkflowRules.FilterRoles(Roles, None, None, 1, 1, _ => false));
    }

    private static WorkflowStateMachine Item(string action, int priority, string resulting = "X") =>
        new WorkflowStateMachine { Action = action, Priority = priority, ResultingState = resulting };

    [Fact]
    public void Merge_keeps_one_item_per_action_and_replaces_only_with_a_higher_priority()
    {
        var current = new Dictionary<string, WorkflowStateMachine>();
        WorkflowRules.MergeByPriority(current, new[] { Item("APPROVE", 1, "A"), Item("REJECT", 0, "R") });
        WorkflowRules.MergeByPriority(current, new[] { Item("APPROVE", 1, "B"), Item("REJECT", 2, "S"), Item("CANCEL", 0, "C") });

        Assert.Equal(3, current.Count);
        Assert.Equal("A", current["APPROVE"].ResultingState);   // equal priority: the first one stays
        Assert.Equal("S", current["REJECT"].ResultingState);    // higher priority replaces
        Assert.Equal("C", current["CANCEL"].ResultingState);
    }
}
