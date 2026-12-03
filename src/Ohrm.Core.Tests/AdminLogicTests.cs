using Ohrm.Core.Api;
using Ohrm.Core.Organization;
using Xunit;

namespace Ohrm.Core.Tests;

public class SubunitTreeBuilderTests
{
    private static SubunitView V(int id, string name, int level, int left, int right) => new SubunitView(id, name, null, null, level, left, right);

    [Fact]
    public void Empty_list_gives_an_empty_tree()
    {
        Assert.Empty(SubunitTreeBuilder.Build(Array.Empty<SubunitView>()));
    }

    [Fact]
    public void Flat_tree_order_becomes_nested_children()
    {
        // Org(1..8) -> Eng(2..5) -> Backend(3..4) ; Org -> Sales(6..7)
        var flat = new[]
        {
            V(1, "Org", 0, 1, 8),
            V(2, "Eng", 1, 2, 5),
            V(4, "Backend", 2, 3, 4),
            V(3, "Sales", 1, 6, 7),
        };

        var roots = SubunitTreeBuilder.Build(flat);

        var org = Assert.Single(roots);
        Assert.Equal("Org", org.Name);
        Assert.Equal(new[] { "Eng", "Sales" }, org.Children.Select(c => c.Name).ToArray());
        Assert.Equal(new[] { "Backend" }, org.Children[0].Children.Select(c => c.Name).ToArray());
        Assert.Empty(org.Children[1].Children);
    }

    [Fact]
    public void Returning_to_a_shallower_level_closes_the_deeper_branches()
    {
        var flat = new[]
        {
            V(1, "Org", 0, 1, 10),
            V(2, "A", 1, 2, 5),
            V(3, "A1", 2, 3, 4),
            V(4, "B", 1, 6, 9),
            V(5, "B1", 2, 7, 8),
        };

        var org = Assert.Single(SubunitTreeBuilder.Build(flat));
        Assert.Equal(new[] { "A1" }, org.Children[0].Children.Select(c => c.Name).ToArray());
        Assert.Equal(new[] { "B1" }, org.Children[1].Children.Select(c => c.Name).ToArray());
    }

    [Fact]
    public void A_depth_limited_list_still_builds()
    {
        // only levels 0 and 1 were requested
        var flat = new[] { V(1, "Org", 0, 1, 8), V(2, "Eng", 1, 2, 5), V(3, "Sales", 1, 6, 7) };
        var org = Assert.Single(SubunitTreeBuilder.Build(flat));
        Assert.Equal(2, org.Children.Count);
    }
}

public class FieldErrorsTests
{
    [Fact]
    public void No_errors_means_no_exception()
    {
        var errors = new FieldErrors();
        errors.RequireString("name", "ok", 10);
        errors.OptionalString("note", null, 5);
        errors.ThrowIfAny();
        Assert.False(errors.Any);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_required_strings_are_reported(string? value)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", value, 10);
        var ex = Assert.Throws<InvalidParamApiException>(() => errors.ThrowIfAny());
        Assert.Equal(new[] { "Required" }, ex.Errors["name"]);
    }

    [Fact]
    public void Too_long_strings_are_reported_with_the_limit()
    {
        var errors = new FieldErrors();
        errors.RequireString("name", new string('x', 11), 10);
        errors.OptionalString("note", new string('y', 6), 5);
        var ex = Assert.Throws<InvalidParamApiException>(() => errors.ThrowIfAny());
        Assert.Contains("10", ex.Errors["name"][0]);
        Assert.Contains("5", ex.Errors["note"][0]);
    }

    [Fact]
    public void Several_messages_for_one_field_are_kept()
    {
        var errors = new FieldErrors();
        errors.Add("password", "too short");
        errors.Add("password", "needs a digit");
        var ex = Assert.Throws<InvalidParamApiException>(() => errors.ThrowIfAny());
        Assert.Equal(new[] { "too short", "needs a digit" }, ex.Errors["password"]);
        Assert.Equal(422, ex.Status);
    }
}

public class IdListTests
{
    [Fact]
    public void Valid_ids_are_returned_without_duplicates()
    {
        Assert.Equal(new[] { 3, 1, 2 }, IdList.Require(new[] { 3, 1, 3, 2, 1 }));
    }

    [Theory]
    [InlineData(null)]
    public void Missing_ids_are_rejected(int[]? ids)
    {
        var ex = Assert.Throws<InvalidParamApiException>(() => IdList.Require(ids));
        Assert.True(ex.Errors.ContainsKey("ids"));
    }

    [Fact]
    public void Empty_ids_are_rejected()
    {
        Assert.Throws<InvalidParamApiException>(() => IdList.Require(Array.Empty<int>()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    public void Non_positive_ids_are_rejected(int bad)
    {
        Assert.Throws<InvalidParamApiException>(() => IdList.Require(new[] { 1, bad }));
    }

    [Fact]
    public void Too_many_ids_are_rejected()
    {
        var ids = Enumerable.Range(1, IdList.MaxIds + 1).ToArray();
        Assert.Throws<InvalidParamApiException>(() => IdList.Require(ids));
    }

    [Fact]
    public void Exactly_the_maximum_is_accepted()
    {
        var ids = Enumerable.Range(1, IdList.MaxIds).ToArray();
        Assert.Equal(IdList.MaxIds, IdList.Require(ids).Count);
    }
}
