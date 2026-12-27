using System.Collections;
using System.Text;

namespace Ohrm.Core.Mailing;

/// <summary>
/// The subset of Twig that the notification templates of OrangeHRM use (TemplateHelper::renderTemplate): <c>{{ name }}</c>, <c>{{ item['key'] }}</c>,
/// <c>{% for item in items %}</c> and <c>{% if items %}</c> with their end tags. Output is HTML-escaped like Twig's default "html" strategy (the
/// original renders subjects the same way); an unknown variable prints nothing, and one newline right after a <c>{% %}</c> tag is dropped, as Twig does.
/// </summary>
public static class TemplateRenderer
{
    private abstract record Node;

    private sealed record Text(string Value) : Node;

    private sealed record Output(string[] Path) : Node;

    private sealed record For(string Variable, string[] Source, List<Node> Body) : Node;

    private sealed record If(string[] Condition, List<Node> Body) : Node;

    public static string Render(string template, IReadOnlyDictionary<string, object?> variables)
    {
        var position = 0;
        var nodes = Parse(template, ref position, null);
        var sb = new StringBuilder();
        Emit(nodes, new Dictionary<string, object?>(variables), sb);
        return sb.ToString();
    }

    // ---- parsing -------------------------------------------------------------------------------------------------------

    private static List<Node> Parse(string t, ref int pos, string? stopAt)
    {
        var nodes = new List<Node>();
        while (pos < t.Length)
        {
            var open = IndexOfTag(t, pos, out var kind);
            if (open < 0)
            {
                nodes.Add(new Text(t.Substring(pos)));
                pos = t.Length;
                break;
            }
            if (open > pos)
            {
                nodes.Add(new Text(t.Substring(pos, open - pos)));
            }
            var close = t.IndexOf(kind == '{' ? "}}" : "%}", open + 2, StringComparison.Ordinal);
            if (close < 0)
            {
                throw new FormatException("Unclosed tag in template");
            }
            var inner = t.Substring(open + 2, close - open - 2).Trim();
            pos = close + 2;
            if (kind == '{')
            {
                nodes.Add(new Output(ParsePath(inner)));
                continue;
            }
            if (pos < t.Length && t[pos] == '\n')
            {
                pos++;
            }
            var words = inner.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            switch (words.Length > 0 ? words[0] : string.Empty)
            {
                case "for":
                    if (words.Length != 4 || words[2] != "in")
                    {
                        throw new FormatException("Unsupported for tag: " + inner);
                    }
                    nodes.Add(new For(words[1], ParsePath(words[3]), Parse(t, ref pos, "endfor")));
                    break;
                case "if":
                    nodes.Add(new If(ParsePath(inner.Substring(2).Trim()), Parse(t, ref pos, "endif")));
                    break;
                case "endfor":
                case "endif":
                    if (words[0] != stopAt)
                    {
                        throw new FormatException("Unexpected " + words[0]);
                    }
                    return nodes;
                default:
                    throw new FormatException("Unsupported tag: " + inner);
            }
        }
        if (stopAt != null)
        {
            throw new FormatException("Missing " + stopAt);
        }
        return nodes;
    }

    private static int IndexOfTag(string t, int from, out char kind)
    {
        var a = t.IndexOf("{{", from, StringComparison.Ordinal);
        var b = t.IndexOf("{%", from, StringComparison.Ordinal);
        if (a < 0 && b < 0)
        {
            kind = ' ';
            return -1;
        }
        if (b < 0 || (a >= 0 && a < b))
        {
            kind = '{';
            return a;
        }
        kind = '%';
        return b;
    }

    /// <summary>name, name['key'], name["key"], name.key (chains allowed).</summary>
    private static string[] ParsePath(string expression)
    {
        var parts = new List<string>();
        var i = 0;
        var name = new StringBuilder();
        while (i < expression.Length && (char.IsLetterOrDigit(expression[i]) || expression[i] == '_'))
        {
            name.Append(expression[i++]);
        }
        if (name.Length == 0)
        {
            throw new FormatException("Unsupported expression: " + expression);
        }
        parts.Add(name.ToString());
        while (i < expression.Length)
        {
            if (expression[i] == '[')
            {
                var quote = expression[i + 1];
                var end = expression.IndexOf(quote, i + 2);
                parts.Add(expression.Substring(i + 2, end - i - 2));
                i = expression.IndexOf(']', end) + 1;
            }
            else if (expression[i] == '.')
            {
                var start = ++i;
                while (i < expression.Length && (char.IsLetterOrDigit(expression[i]) || expression[i] == '_'))
                {
                    i++;
                }
                parts.Add(expression.Substring(start, i - start));
            }
            else if (char.IsWhiteSpace(expression[i]))
            {
                i++;
            }
            else
            {
                throw new FormatException("Unsupported expression: " + expression);
            }
        }
        return parts.ToArray();
    }

    // ---- evaluation ----------------------------------------------------------------------------------------------------

    private static void Emit(List<Node> nodes, Dictionary<string, object?> scope, StringBuilder sb)
    {
        foreach (var node in nodes)
        {
            switch (node)
            {
                case Text t:
                    sb.Append(t.Value);
                    break;
                case Output o:
                    sb.Append(HtmlEscape(Stringify(Resolve(o.Path, scope))));
                    break;
                case If c:
                    if (Truthy(Resolve(c.Condition, scope)))
                    {
                        Emit(c.Body, scope, sb);
                    }
                    break;
                case For f:
                    if (Resolve(f.Source, scope) is IEnumerable items and not string)
                    {
                        foreach (var item in items)
                        {
                            var inner = new Dictionary<string, object?>(scope) { [f.Variable] = item };
                            Emit(f.Body, inner, sb);
                        }
                    }
                    break;
            }
        }
    }

    private static object? Resolve(string[] path, Dictionary<string, object?> scope)
    {
        scope.TryGetValue(path[0], out var current);
        for (var i = 1; i < path.Length; i++)
        {
            current = current switch
            {
                IReadOnlyDictionary<string, object?> d => d.TryGetValue(path[i], out var v) ? v : null,
                IDictionary<string, object?> d2 => d2.TryGetValue(path[i], out var v2) ? v2 : null,
                _ => null,
            };
        }
        return current;
    }

    /// <summary>PHP truthiness: null, false, 0, "", "0" and an empty array are false.</summary>
    public static bool Truthy(object? value) => value switch
    {
        null => false,
        bool b => b,
        string s => s != string.Empty && s != "0",
        int i => i != 0,
        double d => d != 0,
        decimal m => m != 0,
        IEnumerable e => e.Cast<object?>().Any(),
        _ => true,
    };

    private static string Stringify(object? value) => value switch
    {
        null => string.Empty,
        bool b => b ? "1" : string.Empty,
        double d => d.ToString("0.################", System.Globalization.CultureInfo.InvariantCulture),
        decimal m => m.ToString("0.################", System.Globalization.CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    /// <summary>htmlspecialchars with ENT_QUOTES: &amp; &lt; &gt; &quot; &#039;.</summary>
    public static string HtmlEscape(string s)
    {
        if (s.Length == 0)
        {
            return s;
        }
        var sb = new StringBuilder(s.Length + 8);
        foreach (var c in s)
        {
            sb.Append(c switch { '&' => "&amp;", '<' => "&lt;", '>' => "&gt;", '"' => "&quot;", '\'' => "&#039;", _ => c.ToString() });
        }
        return sb.ToString();
    }
}

/// <summary>PHP <c>serialize()</c> of a list of strings, the format Doctrine's "array" type stores in ohrm_mail_queue (to_list, cc_list, bcc_list).</summary>
public static class PhpSerializer
{
    public static string SerializeStrings(IReadOnlyList<string> values)
    {
        var sb = new StringBuilder();
        sb.Append("a:").Append(values.Count).Append(":{");
        for (var i = 0; i < values.Count; i++)
        {
            sb.Append("i:").Append(i).Append(";s:").Append(Encoding.UTF8.GetByteCount(values[i])).Append(":\"").Append(values[i]).Append("\";");
        }
        sb.Append('}');
        return sb.ToString();
    }

    /// <summary>Reads back what <see cref="SerializeStrings"/> wrote; an empty or unreadable value gives an empty list.</summary>
    public static List<string> DeserializeStrings(string? text)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(text) || !text.StartsWith("a:", StringComparison.Ordinal))
        {
            return result;
        }
        var bytes = Encoding.UTF8.GetBytes(text);
        var pos = text.IndexOf('{') + 1;
        // positions are tracked in bytes because s:LEN counts bytes
        var bytePos = Encoding.UTF8.GetByteCount(text.AsSpan(0, pos));
        while (bytePos < bytes.Length && bytes[bytePos] != (byte)'}')
        {
            while (bytes[bytePos] != (byte)';')
            {
                bytePos++;
            }
            bytePos++; // after "i:N;"
            if (bytes[bytePos] != (byte)'s')
            {
                return result;
            }
            var colon = Array.IndexOf(bytes, (byte)':', bytePos + 2);
            var length = int.Parse(Encoding.ASCII.GetString(bytes, bytePos + 2, colon - bytePos - 2));
            var start = colon + 2;
            result.Add(Encoding.UTF8.GetString(bytes, start, length));
            bytePos = start + length + 2; // closing quote and semicolon
        }
        return result;
    }
}
