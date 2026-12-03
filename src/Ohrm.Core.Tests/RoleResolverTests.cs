using Ohrm.Core.Authorization;
using Xunit;

namespace Ohrm.Core.Tests;

public class RoleResolverTests
{
    private sealed class FakeFacts : IRoleFacts
    {
        public bool ProjectAdmin { get; init; }
        public bool HiringManager { get; init; }
        public bool Interviewer { get; init; }
        public bool Supervisor { get; init; }
        public bool Reviewer { get; init; }
        public int Calls { get; private set; }

        public Task<bool> IsProjectAdminAsync(int empNumber, CancellationToken ct = default) { Calls++; return Task.FromResult(ProjectAdmin); }
        public Task<bool> IsHiringManagerAsync(int empNumber, CancellationToken ct = default) { Calls++; return Task.FromResult(HiringManager); }
        public Task<bool> IsInterviewerAsync(int empNumber, CancellationToken ct = default) { Calls++; return Task.FromResult(Interviewer); }
        public Task<bool> IsSupervisorAsync(int empNumber, CancellationToken ct = default) { Calls++; return Task.FromResult(Supervisor); }
        public Task<bool> IsTrackerReviewerAsync(int empNumber, CancellationToken ct = default) { Calls++; return Task.FromResult(Reviewer); }
    }

    [Fact]
    public async Task Admin_with_an_employee_also_gets_ess()
    {
        var roles = await new RoleResolver(new FakeFacts()).ComputeRoleNamesAsync("Admin", 7);
        Assert.Equal(new[] { "Admin", "ESS" }, roles);
    }

    [Fact]
    public async Task Ess_is_not_duplicated_for_an_ess_user()
    {
        var roles = await new RoleResolver(new FakeFacts()).ComputeRoleNamesAsync("ESS", 7);
        Assert.Equal(new[] { "ESS" }, roles);
    }

    [Fact]
    public async Task Computed_roles_are_added_in_the_php_order()
    {
        var facts = new FakeFacts { ProjectAdmin = true, HiringManager = true, Interviewer = true, Supervisor = true, Reviewer = true };
        var roles = await new RoleResolver(facts).ComputeRoleNamesAsync("ESS", 7);
        Assert.Equal(new[] { "ESS", "ProjectAdmin", "HiringManager", "Interviewer", "Supervisor", "Reviewer" }, roles);
    }

    [Fact]
    public async Task Only_matching_facts_add_roles()
    {
        var roles = await new RoleResolver(new FakeFacts { Supervisor = true }).ComputeRoleNamesAsync("Admin", 7);
        Assert.Equal(new[] { "Admin", "ESS", "Supervisor" }, roles);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task Without_an_employee_only_the_base_role_applies_and_nothing_is_queried(int? empNumber)
    {
        var facts = new FakeFacts { Supervisor = true, ProjectAdmin = true };
        var roles = await new RoleResolver(facts).ComputeRoleNamesAsync("Admin", empNumber);
        Assert.Equal(new[] { "Admin" }, roles);
        Assert.Equal(0, facts.Calls);
    }
}
