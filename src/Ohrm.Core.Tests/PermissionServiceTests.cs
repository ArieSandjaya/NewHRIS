using Ohrm.Core.Authorization;
using Xunit;

namespace Ohrm.Core.Tests;

public class PermissionServiceTests
{
    private static readonly SeedData Seed = Fixtures.LoadSeed();
    private static readonly GoldenData Golden = Fixtures.LoadGolden();

    public static IEnumerable<object[]> ScenarioIndexes()
    {
        var golden = Fixtures.LoadGolden();
        for (var i = 0; i < golden.Scenarios.Count; i++)
        {
            yield return new object[] { i };
        }
    }

    private static PermissionService NewService() => new PermissionService(new FakePermissionStore(Seed));

    private static bool Same(ResourcePermission actual, bool[] expected)
    {
        return actual.CanRead == expected[0] && actual.CanCreate == expected[1] && actual.CanUpdate == expected[2] && actual.CanDelete == expected[3];
    }

    private static string Describe(ResourcePermission p) => $"[{p.CanRead},{p.CanCreate},{p.CanUpdate},{p.CanDelete}]";

    private static void AssertNoMismatches(List<string> mismatches, string what, GoldenScenario scenario)
    {
        Assert.True(
            mismatches.Count == 0,
            $"{what} for roles [{string.Join(",", scenario.Roles)}]: {mismatches.Count} mismatches, first: " + string.Join(" | ", mismatches.Take(10)));
    }

    [Theory]
    [MemberData(nameof(ScenarioIndexes))]
    public async Task Api_permissions_match_the_reference(int index)
    {
        var scenario = Golden.Scenarios[index];
        var service = NewService();
        var mismatches = new List<string>();
        foreach (var pair in scenario.Api)
        {
            var actual = await service.GetApiPermissionsAsync(pair.Key, scenario.Roles);
            if (!Same(actual, pair.Value))
            {
                mismatches.Add($"{pair.Key}: got {Describe(actual)} expected [{string.Join(",", pair.Value)}]");
            }
        }
        AssertNoMismatches(mismatches, $"{scenario.Api.Count} APIs", scenario);
    }

    [Theory]
    [MemberData(nameof(ScenarioIndexes))]
    public async Task Screen_permissions_match_the_reference(int index)
    {
        var scenario = Golden.Scenarios[index];
        var service = NewService();
        var mismatches = new List<string>();
        foreach (var pair in scenario.Screen)
        {
            var slash = pair.Key.IndexOf('/');
            var module = pair.Key.Substring(0, slash);
            var url = pair.Key.Substring(slash + 1);
            var actual = await service.GetScreenPermissionsAsync(module, url, scenario.Roles);
            if (!Same(actual, pair.Value))
            {
                mismatches.Add($"{pair.Key}: got {Describe(actual)} expected [{string.Join(",", pair.Value)}]");
            }
        }
        AssertNoMismatches(mismatches, $"{scenario.Screen.Count} screens", scenario);
    }

    [Theory]
    [MemberData(nameof(ScenarioIndexes))]
    public async Task Data_group_permissions_match_the_reference(int index)
    {
        var scenario = Golden.Scenarios[index];
        var service = NewService();
        var mismatches = new List<string>();
        foreach (var pair in scenario.DataGroup)
        {
            var bar = pair.Key.LastIndexOf('|');
            var name = pair.Key.Substring(0, bar);
            var self = pair.Key.Substring(bar + 1) == "1";
            var actual = await service.GetDataGroupPermissionsAsync(name, scenario.Roles, self);
            if (!Same(actual, pair.Value))
            {
                mismatches.Add($"{pair.Key}: got {Describe(actual)} expected [{string.Join(",", pair.Value)}]");
            }
        }
        AssertNoMismatches(mismatches, $"{scenario.DataGroup.Count} data-group lookups", scenario);
    }

    // ---- facts that were read from the PHP code and must never regress --------------------------------------------

    [Fact]
    public async Task Unregistered_screen_is_open_to_everyone()
    {
        var p = await NewService().GetScreenPermissionsAsync("pim", "thisScreenIsNotRegistered", new[] { RoleNames.Ess });
        Assert.Equal(ResourcePermission.All, p);
    }

    [Fact]
    public async Task Unregistered_screen_is_open_even_without_roles()
    {
        var p = await NewService().GetScreenPermissionsAsync("pim", "thisScreenIsNotRegistered", Array.Empty<string>());
        Assert.Equal(ResourcePermission.All, p);
    }

    [Fact]
    public async Task Registered_screen_without_a_matching_role_row_is_denied()
    {
        // admin/viewJobTitleList is registered for Admin only
        var p = await NewService().GetScreenPermissionsAsync("admin", "viewJobTitleList", new[] { RoleNames.Ess });
        Assert.Equal(ResourcePermission.None, p);
    }

    [Fact]
    public async Task Admin_may_read_nationalities_but_ess_may_not()
    {
        const string api = @"OrangeHRM\Admin\Api\NationalityAPI";
        var service = NewService();
        Assert.True((await service.GetApiPermissionsAsync(api, new[] { RoleNames.Admin })).Allows("GET"));
        Assert.False((await service.GetApiPermissionsAsync(api, new[] { RoleNames.Ess })).Allows("GET"));
    }

    [Fact]
    public async Task Unknown_api_is_denied()
    {
        var p = await NewService().GetApiPermissionsAsync(@"OrangeHRM\Nope\Api\NopeAPI", new[] { RoleNames.Admin });
        Assert.Equal(ResourcePermission.None, p);
    }

    [Fact]
    public async Task No_roles_means_no_api_access()
    {
        var p = await NewService().GetApiPermissionsAsync(@"OrangeHRM\Admin\Api\NationalityAPI", Array.Empty<string>());
        Assert.Equal(ResourcePermission.None, p);
    }

    [Fact]
    public async Task Permissions_of_several_roles_are_or_ed()
    {
        const string api = @"OrangeHRM\Admin\Api\NationalityAPI";
        var combined = await NewService().GetApiPermissionsAsync(api, new[] { RoleNames.Ess, RoleNames.Admin });
        var adminOnly = await NewService().GetApiPermissionsAsync(api, new[] { RoleNames.Admin });
        Assert.Equal(adminOnly, combined);
    }

    [Theory]
    [InlineData("GET", true, false, false, false)]
    [InlineData("POST", false, true, false, false)]
    [InlineData("PUT", false, false, true, false)]
    [InlineData("DELETE", false, false, false, true)]
    public void Http_methods_map_to_single_permissions(string method, bool r, bool c, bool u, bool d)
    {
        var only = new ResourcePermission(r, c, u, d);
        Assert.True(only.Allows(method));
        Assert.False(ResourcePermission.None.Allows(method));
        // every other method is denied even for a full permission
        foreach (var other in new[] { "GET", "POST", "PUT", "DELETE" }.Where(m => m != method))
        {
            Assert.False(only.Allows(other));
        }
    }

    [Theory]
    [InlineData("PATCH")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    public void Unsupported_http_methods_are_never_allowed(string method)
    {
        Assert.False(ResourcePermission.All.Allows(method));
    }
}
