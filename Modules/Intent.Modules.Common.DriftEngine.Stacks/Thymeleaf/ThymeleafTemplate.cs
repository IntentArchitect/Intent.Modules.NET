using System.Net;
using System.Text;

namespace Intent.Modules.Common.DriftEngine.Stacks.Thymeleaf;

/// <summary>A request a template makes: a link, a form, or an htmx request, with its verb, its application path and where.</summary>
internal sealed record ThymeleafLink(string Verb, string Url, string Attribute, Span At);

/// <summary>Another template a template uses: <c>th:replace</c>, <c>th:insert</c>, <c>th:include</c> or <c>layout:decorate</c>.</summary>
internal sealed record ThymeleafInclude(string View, string Attribute, Span At);

/// <summary>A named fragment a template declares: <c>layout:fragment</c> or <c>th:fragment</c>.</summary>
internal sealed record ThymeleafFragment(string Name, Span At);

/// <summary>
/// One Thymeleaf template as its markup states it: the layout it decorates (the Layout Dialect's <c>layout:decorate</c>), the
/// templates it includes, the fragments it declares, its links, forms and htmx requests, and its <c>&lt;title&gt;</c>. Read
/// with its own scanner of HTML's tags; every attribute is read in its <c>th:</c>, <c>data-th-</c> and plain forms, a
/// <c>th:</c> one replacing the plain one at run time.
/// </summary>
internal sealed class ThymeleafTemplate
{
    private static readonly string[] HtmxVerbs = ["get", "post", "put", "patch", "delete"];

    private ThymeleafTemplate(string path, string view)
    {
        Path = path;
        View = view;
    }

    /// <summary>The file, relative to the output folder.</summary>
    public string Path { get; }

    /// <summary>The view name Spring resolves to it: its path under the templates folder without <c>.html</c> (<c>partials/cart</c>).</summary>
    public string View { get; }

    /// <summary>Its name as the User Interface designer names a page: its file's, without the extension.</summary>
    public string Name => View.Contains('/') ? View[(View.LastIndexOf('/') + 1)..] : View;

    /// <summary>The folder under the templates folder that holds it (<c>partials</c>), empty at its root.</summary>
    public string Folder => View.Contains('/') ? View[..View.LastIndexOf('/')] : "";

    public ThymeleafInclude? Decorates { get; private set; }

    public List<ThymeleafInclude> Includes { get; } = [];

    public List<ThymeleafFragment> LayoutFragments { get; } = [];

    public List<ThymeleafFragment> Fragments { get; } = [];

    public List<ThymeleafLink> Links { get; } = [];

    /// <summary>The <c>&lt;title&gt;</c>'s text, with each value the template fills in as <c>{...}</c>, and where.</summary>
    public (string Text, Span At)? Title { get; private set; }

    public static ThymeleafTemplate Parse(string path, string view, string text)
    {
        var template = new ThymeleafTemplate(path, view);
        var i = 0;
        while (i < text.Length)
        {
            if (At(text, i, "<!--"))
            {
                i = Skip(text, i, "-->");
            }
            else if (text[i] == '<' && i + 1 < text.Length && char.IsLetter(text[i + 1]))
            {
                i = template.Tag(text, i);
            }
            else
            {
                i++;
            }
        }

        return template;
    }

    private int Tag(string text, int start)
    {
        var i = start + 1;
        var nameStart = i;
        while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] is '-' or ':' or '_'))
        {
            i++;
        }

        var name = text[nameStart..i].ToLowerInvariant();
        var attributes = new Dictionary<string, (string? Value, Span At)>(StringComparer.OrdinalIgnoreCase);
        while (i < text.Length && text[i] != '>')
        {
            if (char.IsWhiteSpace(text[i]) || text[i] == '/')
            {
                i++;
                continue;
            }

            var attributeStart = i;
            while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] != '=' && text[i] != '>' && text[i] != '/')
            {
                i++;
            }

            var attribute = text[attributeStart..i];
            string? value = null;
            if (i < text.Length && text[i] == '=')
            {
                i++;
                if (i < text.Length && text[i] is '"' or '\'')
                {
                    var quote = text[i++];
                    var valueStart = i;
                    while (i < text.Length && text[i] != quote)
                    {
                        i++;
                    }

                    value = WebUtility.HtmlDecode(text[valueStart..Math.Min(i, text.Length)]);
                    i++;
                }
                else
                {
                    var valueStart = i;
                    while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] != '>')
                    {
                        i++;
                    }

                    value = WebUtility.HtmlDecode(text[valueStart..i]);
                }
            }

            if (attribute.Length > 0)
            {
                attributes.TryAdd(attribute, (value, SpanAt(text, attributeStart)));
            }
        }

        i++;
        Read(name, attributes, text, i, SpanAt(text, start));
        if (name is "script" or "style")
        {
            var close = text.IndexOf("</" + name, i, StringComparison.OrdinalIgnoreCase);
            i = close < 0 ? text.Length : close;
        }

        return i;
    }

    private void Read(string tag, Dictionary<string, (string? Value, Span At)> attributes, string text, int contentStart, Span at)
    {
        // A th: attribute replaces the plain one when the template is rendered; data-th- is HTML5-valid th:.
        (string Name, string Value, Span At)? Attribute(string name)
        {
            foreach (var form in new[] { $"th:{name}", $"data-th-{name}", name })
            {
                if (attributes.TryGetValue(form, out var found) && found.Value is not null)
                {
                    return (form, found.Value, found.At);
                }
            }

            return null;
        }

        if ((attributes.GetValueOrDefault("layout:decorate").Value ?? attributes.GetValueOrDefault("layout:decorator").Value ?? attributes.GetValueOrDefault("data-layout-decorate").Value) is { } decorate
            && ThymeleafExpressions.Template(decorate) is { } layout)
        {
            var name = attributes.ContainsKey("layout:decorate") ? "layout:decorate" : attributes.ContainsKey("layout:decorator") ? "layout:decorator" : "data-layout-decorate";
            Decorates = new ThymeleafInclude(layout, name, attributes[name].At);
        }

        foreach (var include in new[] { "replace", "insert", "include" })
        {
            if (Attribute(include) is { } found && found.Name != include && ThymeleafExpressions.Template(found.Value) is { } view)
            {
                Includes.Add(new ThymeleafInclude(view, found.Name, found.At));
            }
        }

        if ((attributes.TryGetValue("layout:fragment", out var layoutFragment) || attributes.TryGetValue("data-layout-fragment", out layoutFragment)) && layoutFragment.Value is { } region)
        {
            LayoutFragments.Add(new ThymeleafFragment(region.Trim(), layoutFragment.At));
        }

        if (Attribute("fragment") is { } fragment && fragment.Name != "fragment")
        {
            var declared = fragment.Value.Trim();
            var parameters = declared.IndexOf('(');
            Fragments.Add(new ThymeleafFragment((parameters < 0 ? declared : declared[..parameters]).Trim(), fragment.At));
        }

        switch (tag)
        {
            case "a" when Attribute("href") is { } href:
                Add("GET", href);
                break;
            case "form" when Attribute("action") is { } action:
                var method = Attribute("method")?.Value.Trim() is { Length: > 0 } written ? written.Trim('\'').ToUpperInvariant() : "GET";
                Add(method, action);
                break;
            case "title":
                Title ??= (Shown(text, contentStart, Attribute("text")), at);
                break;
        }

        foreach (var verb in HtmxVerbs)
        {
            foreach (var form in new[] { $"hx-{verb}", $"data-hx-{verb}", $"th:hx-{verb}", $"hx:{verb}" })
            {
                if (attributes.TryGetValue(form, out var htmx) && htmx.Value is not null)
                {
                    Add(verb.ToUpperInvariant(), (form, htmx.Value, htmx.At));
                    break;
                }
            }
        }
    }

    private void Add(string verb, (string Name, string Value, Span At) attribute)
    {
        if (ThymeleafExpressions.Url(attribute.Value) is { } url)
        {
            Links.Add(new ThymeleafLink(verb, url, attribute.Name, attribute.At));
        }
    }

    /// <summary>
    /// What a <c>&lt;title&gt;</c> shows: a <c>th:text</c> of a text literal (<c>th:text="'Orders'"</c>), else its content, each
    /// value it fills in (<c>[[${name}]]</c>, a <c>th:text</c> expression) shown as <c>{...}</c>.
    /// </summary>
    private static string Shown(string text, int contentStart, (string Name, string Value, Span At)? replaced)
    {
        if (replaced is { } th)
        {
            var value = th.Value.Trim();
            return value.Length >= 2 && value[0] == '\'' && value[^1] == '\'' && !value[1..^1].Contains('\'') ? value[1..^1] : "{" + value + "}";
        }

        var end = text.IndexOf("</title", contentStart, StringComparison.OrdinalIgnoreCase);
        var content = text[contentStart..(end < 0 ? text.Length : end)];
        var shown = new StringBuilder();
        var i = 0;
        while (i < content.Length)
        {
            if (At(content, i, "[[") || At(content, i, "[("))
            {
                var close = content.IndexOf(content[i + 1] == '[' ? "]]" : ")]", i + 2, StringComparison.Ordinal);
                shown.Append('{').Append(close < 0 ? "" : content[(i + 2)..close].Trim()).Append('}');
                i = close < 0 ? content.Length : close + 2;
            }
            else
            {
                shown.Append(content[i++]);
            }
        }

        return string.Join(' ', WebUtility.HtmlDecode(shown.ToString()).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private Span SpanAt(string text, int index)
    {
        var line = 1;
        var lineStart = 0;
        for (var j = 0; j < index && j < text.Length; j++)
        {
            if (text[j] == '\n')
            {
                line++;
                lineStart = j + 1;
            }
        }

        return new Span(Path, line, index - lineStart + 1);
    }

    private static bool At(string text, int i, string token) => string.CompareOrdinal(text, i, token, 0, token.Length) == 0;

    private static int Skip(string text, int i, string close)
    {
        var end = text.IndexOf(close, i + 2, StringComparison.Ordinal);
        return end < 0 ? text.Length : end + close.Length;
    }
}

/// <summary>
/// The parts of Thymeleaf's Standard Expression syntax a template's links and includes are written in: link expressions
/// <c>@{/path/{id}(id=${x})}</c>, a variable expression building a URL from a text literal <c>${'/products?page=' + n}</c>,
/// literal substitutions <c>|/orders/${n}|</c>, and fragment expressions <c>~{partials/products :: products}</c>.
/// </summary>
internal static class ThymeleafExpressions
{
    /// <summary>A path segment the template fills in at run time.</summary>
    public const string Dynamic = "{*}";

    /// <summary>
    /// The application path a link attribute's value goes to, without its query or fragment, a segment the template fills in
    /// as <c>{...}</c>; null for a value that isn't an application path (<c>#</c>, <c>javascript:</c>, another host, a URL the
    /// template computes whole).
    /// </summary>
    public static string? Url(string? value)
    {
        var text = value?.Trim() ?? "";
        if (text.Length == 0)
        {
            return null;
        }

        if (text.StartsWith("@{", StringComparison.Ordinal) && text.EndsWith('}'))
        {
            return Path(LinkPath(text[2..^1]), dynamicTail: false);
        }

        if ((text.StartsWith("${", StringComparison.Ordinal) || text.StartsWith("*{", StringComparison.Ordinal)) && text.EndsWith('}'))
        {
            var inner = text[2..^1];
            var start = inner.IndexOf('\'');
            var end = start < 0 ? -1 : inner.IndexOf('\'', start + 1);
            return end < 0 ? null : Path(inner[(start + 1)..end], dynamicTail: inner[(end + 1)..].TrimStart().StartsWith('+'));
        }

        if (text.Length >= 2 && text[0] == '|' && text[^1] == '|')
        {
            var inner = text[1..^1];
            var dollar = inner.IndexOf("${", StringComparison.Ordinal);
            return dollar < 0 ? Path(inner, false) : Path(inner[..dollar], dynamicTail: true);
        }

        return Path(text, false);
    }

    /// <summary>
    /// The template a fragment expression names (<c>~{partials/products :: products}</c> is <c>partials/products</c>); null for one
    /// naming a fragment of the same template (<c>~{:: name}</c>) or a template the template computes.
    /// </summary>
    public static string? Template(string? value)
    {
        var text = value?.Trim() ?? "";
        if (text.StartsWith("~{", StringComparison.Ordinal) && text.EndsWith('}'))
        {
            text = text[2..^1].Trim();
        }

        var selector = text.IndexOf("::", StringComparison.Ordinal);
        var name = (selector < 0 ? text : text[..selector]).Trim();
        return name.Length == 0 || name.Contains("${", StringComparison.Ordinal) || name.Contains('\'') || name.Contains(' ') ? null : name.TrimStart('/');
    }

    /// <summary>A link expression's path: everything before its parameters' <c>(</c>.</summary>
    private static string LinkPath(string body)
    {
        var depth = 0;
        for (var i = 0; i < body.Length; i++)
        {
            switch (body[i])
            {
                case '{':
                    depth++;
                    break;
                case '}':
                    depth--;
                    break;
                case '(' when depth == 0:
                    return body[..i];
            }
        }

        return body;
    }

    private static string? Path(string text, bool dynamicTail)
    {
        var path = text.Trim();
        var cut = path.IndexOfAny(['?', '#']);
        var hadQuery = cut >= 0;
        if (hadQuery)
        {
            path = path[..cut];
        }

        if (!path.StartsWith('/') || path.StartsWith("//", StringComparison.Ordinal))
        {
            return null;
        }

        if (dynamicTail && !hadQuery && path.EndsWith('/'))
        {
            path += Dynamic;
        }

        return path.Length > 1 ? path.TrimEnd('/') : path;
    }
}
