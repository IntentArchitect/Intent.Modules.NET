using System.Text;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScriptUi;

/// <summary>
/// The file-name syntax file-based routers share (Nuxt's pages, vue-router's file-based routing): a page file's path segment
/// in vue-router's route syntax, and the routes an optional parameter stands for.
/// </summary>
internal static class FileRouteSyntax
{
    /// <summary>
    /// A file's segment in vue-router's syntax: <c>[id]</c> is <c>:id</c>, <c>[[id]]</c> <c>:id?</c>, <c>[id]+</c> <c>:id+</c>,
    /// <c>[[id]]+</c> <c>:id*</c>, and <c>[...slug]</c> <c>:slug</c> followed by <paramref name="catchAll"/> (Nuxt's
    /// <c>(.*)*</c>, vue-router's <c>(.*)</c>). Text around a parameter stays (<c>@[account]</c> is <c>@:account</c>).
    /// </summary>
    public static string Segment(string segment, string catchAll)
    {
        var text = new StringBuilder();
        for (var i = 0; i < segment.Length;)
        {
            if (segment[i] != '[')
            {
                text.Append(segment[i++]);
                continue;
            }

            var optional = segment.AsSpan(i).StartsWith("[[");
            var close = segment.IndexOf(optional ? "]]" : "]", i, StringComparison.Ordinal);
            if (close < 0)
            {
                text.Append(segment[i..]);
                break;
            }

            var inner = segment[(i + (optional ? 2 : 1))..close];
            i = close + (optional ? 2 : 1);
            var repeatable = i < segment.Length && segment[i] == '+';
            if (repeatable)
            {
                i++;
            }

            text.Append(inner.StartsWith("...", StringComparison.Ordinal) ? $":{inner[3..]}{catchAll}"
                : repeatable ? $":{inner}{(optional ? "*" : "+")}"
                : optional ? $":{inner}?"
                : $":{inner}");
        }

        return text.ToString();
    }

    /// <summary>
    /// A route, and where it has an optional parameter alone in a segment, the routes it stands for without and with it, as
    /// a model may state either: <c>/:server?/@:account</c> is also <c>/@:account</c> and <c>/:server/@:account</c>.
    /// </summary>
    public static List<string> Variants(string route)
    {
        var routes = new List<List<string>> { new() };
        var segments = route.Split('/', StringSplitOptions.RemoveEmptyEntries);
        foreach (var segment in segments)
        {
            var optional = segment.StartsWith(':') && segment.EndsWith('?') && segment.IndexOf(':', 1) < 0;
            routes = routes.SelectMany(x => optional
                ? new List<List<string>> { x, new(x) { segment[..^1] } }
                : [new List<string>(x) { segment }]).ToList();
        }

        var all = routes.Select(x => "/" + string.Join("/", x)).ToList();
        if (segments.Any(x => x.StartsWith(':') && x.EndsWith('?')))
        {
            all.Insert(0, "/" + string.Join("/", segments));
        }

        return all;
    }
}
