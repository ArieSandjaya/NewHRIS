using Ohrm.Core.Mailing;
using Xunit;

namespace Ohrm.Core.Tests;

public class MailTemplateTests
{
    private static Dictionary<string, object?> Vars(params (string, object?)[] items) => items.ToDictionary(i => i.Item1, i => i.Item2);

    [Fact]
    public void Variables_are_replaced_and_html_escaped()
    {
        Assert.Equal("Hi Ann &amp; Bob &lt;b&gt; &quot;q&quot; it&#039;s,", TemplateRenderer.Render("Hi {{ name }},", Vars(("name", "Ann & Bob <b> \"q\" it's"))));
    }

    [Fact]
    public void Unknown_variables_print_nothing()
    {
        Assert.Equal("[]", TemplateRenderer.Render("[{{ missing }}]", Vars()));
    }

    [Fact]
    public void Numbers_print_like_php()
    {
        Assert.Equal("2|1.5", TemplateRenderer.Render("{{ a }}|{{ b }}", Vars(("a", 2.0), ("b", 1.5))));
    }

    [Fact]
    public void For_loops_read_dictionary_items_with_bracket_keys()
    {
        var items = new List<Dictionary<string, object?>>
        {
            new() { ["date"] = "2026-12-07", ["duration"] = "8.00" },
            new() { ["date"] = "2026-12-08", ["duration"] = "4.00" },
        };
        var result = TemplateRenderer.Render("{% for d in days %}<{{ d['date'] }}:{{ d['duration'] }}>{% endfor %}", Vars(("days", items)));
        Assert.Equal("<2026-12-07:8.00><2026-12-08:4.00>", result);
    }

    [Fact]
    public void If_uses_php_truthiness()
    {
        const string t = "{% if xs %}yes{% endif %}";
        Assert.Equal("yes", TemplateRenderer.Render(t, Vars(("xs", new List<string> { "a" }))));
        Assert.Equal(string.Empty, TemplateRenderer.Render(t, Vars(("xs", new List<string>()))));
        Assert.Equal(string.Empty, TemplateRenderer.Render(t, Vars()));
        Assert.Equal(string.Empty, TemplateRenderer.Render(t, Vars(("xs", "0"))));
    }

    [Fact]
    public void One_newline_after_a_block_tag_is_dropped_but_not_after_a_variable()
    {
        Assert.Equal("a\nb\n", TemplateRenderer.Render("{% if x %}\na\n{% endif %}\nb\n", Vars(("x", true))).Replace("\n\n", "\n"));
        Assert.Equal("X\n", TemplateRenderer.Render("{{ v }}\n", Vars(("v", "X"))));
        Assert.Equal("a\nb", TemplateRenderer.Render("{% if x %}\na\nb{% endif %}", Vars(("x", true))));
    }

    [Fact]
    public void Nested_loops_and_conditions_render()
    {
        var comments = new List<Dictionary<string, object?>> { new() { ["comment"] = "ok" } };
        var result = TemplateRenderer.Render("{% if c %}{% for x in c %}[{{ x['comment'] }}]{% endfor %}{% endif %}", Vars(("c", comments)));
        Assert.Equal("[ok]", result);
    }

    [Fact]
    public void Unsupported_tags_are_rejected()
    {
        Assert.Throws<FormatException>(() => TemplateRenderer.Render("{% include 'x' %}", Vars()));
        Assert.Throws<FormatException>(() => TemplateRenderer.Render("{% if x %}no end", Vars()));
    }

    [Fact]
    public void Php_serialize_round_trips_strings_with_multibyte_text()
    {
        var list = new List<string> { "a@example.com", "çağrı@example.com" };
        var text = PhpSerializer.SerializeStrings(list);
        Assert.Equal("a:2:{i:0;s:13:\"a@example.com\";i:1;s:20:\"çağrı@example.com\";}", text);
        Assert.Equal(list, PhpSerializer.DeserializeStrings(text));
        Assert.Equal("a:0:{}", PhpSerializer.SerializeStrings(new List<string>()));
        Assert.Empty(PhpSerializer.DeserializeStrings("a:0:{}"));
        Assert.Empty(PhpSerializer.DeserializeStrings(null));
    }
}
