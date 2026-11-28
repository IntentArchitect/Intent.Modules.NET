using System.Text;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScriptUi;
using Intent.Modules.Common.DriftEngine.Stacks.Vite;

namespace Intent.Modules.Common.DriftEngine.Stacks.Vue;

/// <summary>
/// vue-router's file-based routing in a Vite app (<c>vue-router/vite</c>, <c>unplugin-vue-router/vite</c> before vue-router 5),
/// as vue-router reads the routes folders its Vite config gives (<see cref="VueFileRouting"/>): each component file there of a
/// configured extension is a page, routed by its path (<c>[id]</c> a parameter, <c>[[id]]</c> an optional one, <c>[id]+</c> a
/// repeatable one, <c>[...all]</c> a catch-all, <c>index</c> and <c>(group)</c> adding nothing, a dot in a file name a
/// <c>/</c> that nests no component), unless <c>definePage</c> or a <c>&lt;route&gt;</c> block gives its <c>path</c>, plus their
/// <c>alias</c>es. Its name is theirs, else vue-router's own: its path in the folder (<c>/hi/[name]</c>, <c>/users/</c> for
/// <c>users/index</c>). A page with a folder of its name holds those pages as its children. The pages are vue-router records
/// (<see cref="VueCode.Records"/>), so every Vue reader reads them as it reads a router's: kinds, routes, titles, route
/// parameters, named links. The route map the plugin generates isn't read: the page files are what it is generated from.
/// </summary>
internal sealed class VueFileRoutes
{
    private VueFileRoutes(IReadOnlyList<UiCode.RouteRecord> records) => Records = records;

    /// <summary>Every page's routes, as vue-router route records.</summary>
    public IReadOnlyList<UiCode.RouteRecord> Records { get; }

    public static VueFileRoutes? Of(CodeGraph code)
    {
        if (code.Get<VueFileRoutes>() is { } routes)
        {
            return routes;
        }

        if (ViteProjects.Of(code) is not { } projects || projects.All.All(x => x.Routing is null))
        {
            return null;
        }

        code.Set(routes = Read(code, projects));
        return routes;
    }

    private static VueFileRoutes Read(CodeGraph code, ViteProjects projects)
    {
        var pages = new List<(TypeNode Component, string File, string Folder, string Prefix, string Relative)>();
        foreach (var component in code.Types.Where(VueCode.IsVue))
        {
            var file = component.Files.FirstOrDefault(x => x.EndsWith(".vue", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".md", StringComparison.OrdinalIgnoreCase));
            if (file is not null && projects.For(file)?.Routing?.PageOf(file) is { } page)
            {
                pages.Add((component, file, page.Folder, page.Prefix, page.Relative));
            }
        }

        var blocks = code.Get<TypeScriptReader.VueBlocks>();
        var records = new List<UiCode.RouteRecord>();
        foreach (var page in pages.OrderBy(x => x.File, StringComparer.Ordinal))
        {
            var segments = Segments(page.Relative);
            var folder = segments.Count > 1 ? "/" + string.Join("/", segments.SkipLast(1).Where(x => x != "index").Select(Segment)) : "";
            var path = Prefixed(page.Prefix, "/" + string.Join("/", segments.Where(x => x != "index").Select(Segment)));
            var parts = page.Relative.Split('/');
            var name = Prefixed(page.Prefix, "/" + string.Join("/", parts[^1] == "index" ? parts[..^1].Append("") : parts));

            var at = page.Component.At;
            var aliases = new List<string>();
            string? props = null;

            // A <route> block, then definePage, which vue-router merges over it.
            var definition = code.Files.FirstOrDefault(x => x.Path == page.File)?.TopLevel?.Calls.FirstOrDefault(x => x.Name == "definePage")?.Arguments.FirstOrDefault();
            foreach (var block in blocks?.ByFile.GetValueOrDefault(page.File)?.Where(x => x.Tag == "route") ?? [])
            {
                var given = RouteBlock.Read(block.Lang, block.Content);
                if (given.Path is { } blockPath)
                {
                    path = Given(folder, blockPath);
                    at = new Span(page.File, block.Line + given.PathLine);
                }

                name = given.Name ?? name;
                aliases.AddRange(given.Aliases);
                props = given.Props ?? props;
            }

            if (definition is not null)
            {
                if (Member(definition, "path") is { } given && code.StringOf(given) is { Kind: "string", Value: { } written })
                {
                    path = Given(folder, written);
                    at = given.At;
                }

                if (Member(definition, "name") is { } named && code.StringOf(named) is { Kind: "string", Value: { } explicitName })
                {
                    name = explicitName;
                }

                if (Member(definition, "alias") is { } alias)
                {
                    aliases.AddRange((alias.Items.Count > 0 ? alias.Items : [alias]).Select(x => code.StringOf(x)).Where(x => x is { Kind: "string" }).Select(x => x.Value!));
                }

                props = Member(definition, "props")?.Text ?? props;
            }

            var parent = pages.Any(x => x.Folder == page.Folder && x.Relative.StartsWith(page.Relative + "/", StringComparison.Ordinal));
            var routes = FileRouteSyntax.Variants(path).Concat(aliases.SelectMany(FileRouteSyntax.Variants)).Distinct().ToList();
            records.AddRange(routes.Select(x => new UiCode.RouteRecord(x, page.Component, definition, props, at, parent, name)));
        }

        return new VueFileRoutes(records);
    }

    /// <summary>A page's path in its folder as segments, a dot in its file name a <c>/</c> (one inside brackets aside), <c>(group)</c>s dropped.</summary>
    private static List<string> Segments(string relative)
    {
        var parts = relative.Split('/').ToList();
        var last = parts[^1];
        parts.RemoveAt(parts.Count - 1);
        var word = new StringBuilder();
        var depth = 0;
        foreach (var c in last)
        {
            depth += c switch { '[' => 1, ']' => -1, _ => 0 };
            if (c == '.' && depth == 0)
            {
                parts.Add(word.ToString());
                word.Clear();
                continue;
            }

            word.Append(c);
        }

        parts.Add(word.ToString());
        return parts.Where(x => x.Length > 0 && !(x.StartsWith('(') && x.EndsWith(')'))).ToList();
    }

    private static string Segment(string segment) => FileRouteSyntax.Segment(segment, "(.*)");

    /// <summary>A path the page gives itself: absolute as written, else under its folder's.</summary>
    private static string Given(string folder, string path) => path.StartsWith('/') ? path : $"{folder}/{path}";

    /// <summary>A route under its routes folder's prefix (<c>docs/</c>).</summary>
    private static string Prefixed(string prefix, string path) =>
        prefix.Trim('/') is { Length: > 0 } start ? path == "/" ? $"/{start}" : $"/{start}{path}" : path;

    private static ValueNode? Member(ValueNode value, string name) => value.Members.FirstOrDefault(x => x.Member == name)?.Value;
}

/// <summary>
/// What a <c>&lt;route&gt;</c> block gives its page: its <c>path</c>, <c>name</c>, <c>alias</c>es and <c>props</c>, read from
/// its top-level keys, in JSON5 (vue-router's default, JSON included) or YAML (<c>lang="yaml"</c>). What else it says
/// (<c>meta</c>) isn't the page's route.
/// </summary>
internal static class RouteBlock
{
    /// <returns>Its keys' values, and the line of the content its <c>path</c> is on, counted from 0.</returns>
    public static (string? Path, string? Name, IReadOnlyList<string> Aliases, string? Props, int PathLine) Read(string? lang, string content)
    {
        var lines = new Dictionary<string, int>(StringComparer.Ordinal);
        var keys = lang is "yaml" or "yml" ? Yaml(content, lines) : Json5(content, lines);
        IReadOnlyList<string> Values(string key) => keys.GetValueOrDefault(key) ?? [];
        return (Values("path").FirstOrDefault(), Values("name").FirstOrDefault(), Values("alias"), Values("props").FirstOrDefault(), lines.GetValueOrDefault("path"));
    }

    /// <summary>A YAML mapping's top-level keys (no indent): a scalar, a flow sequence <c>[a, b]</c>, or the block sequence under it.</summary>
    private static Dictionary<string, IReadOnlyList<string>> Yaml(string content, Dictionary<string, int> lines)
    {
        var keys = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        List<string>? sequence = null;
        var number = -1;
        foreach (var raw in content.Split('\n'))
        {
            number++;
            var line = raw.TrimEnd('\r');
            var text = line.Trim();
            if (text.Length == 0 || text.StartsWith('#'))
            {
                continue;
            }

            if (line[0] is ' ' or '\t' or '-')
            {
                if (sequence is not null && text.StartsWith("- ", StringComparison.Ordinal))
                {
                    sequence.Add(Unquoted(text[2..].Trim()));
                }

                continue;
            }

            sequence = null;
            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            var key = Unquoted(line[..colon].Trim());
            lines[key] = number;
            var value = line[(colon + 1)..].Trim();
            if (value.Length == 0)
            {
                keys[key] = sequence = [];
            }
            else if (value.StartsWith('[') && value.EndsWith(']'))
            {
                keys[key] = value[1..^1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(Unquoted).ToList();
            }
            else
            {
                keys[key] = [Unquoted(value)];
            }
        }

        return keys;
    }

    /// <summary>A JSON5 object's top-level keys whose values are a string, a literal, or an array of them; other values skipped.</summary>
    private static Dictionary<string, IReadOnlyList<string>> Json5(string content, Dictionary<string, int> lines)
    {
        var keys = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var i = 0;
        Skip(content, ref i);
        if (i >= content.Length || content[i] != '{')
        {
            return keys;
        }

        i++;
        while (true)
        {
            Skip(content, ref i);
            if (i >= content.Length || content[i] == '}')
            {
                return keys;
            }

            var line = content.AsSpan(0, i).Count('\n');
            var key = content[i] is '"' or '\'' ? String(content, ref i) : Word(content, ref i);
            lines[key] = line;
            Skip(content, ref i);
            if (key.Length == 0 || i >= content.Length || content[i] != ':')
            {
                return keys;
            }

            i++;
            Skip(content, ref i);
            var values = new List<string>();
            if (i < content.Length && content[i] == '[')
            {
                i++;
                while (true)
                {
                    Skip(content, ref i);
                    if (i >= content.Length || content[i] == ']')
                    {
                        i++;
                        break;
                    }

                    values.Add(Value(content, ref i));
                    Skip(content, ref i);
                    if (i < content.Length && content[i] == ',')
                    {
                        i++;
                    }
                }
            }
            else
            {
                values.Add(Value(content, ref i));
            }

            keys[key] = values;
            Skip(content, ref i);
            if (i < content.Length && content[i] == ',')
            {
                i++;
            }
        }
    }

    /// <summary>A string, a word (<c>true</c>, a number), or an object or array as written, which ends at the next comma or close at its depth.</summary>
    private static string Value(string content, ref int i)
    {
        if (content[i] is '"' or '\'')
        {
            return String(content, ref i);
        }

        var start = i;
        var depth = 0;
        while (i < content.Length)
        {
            var c = content[i];
            if (c is '"' or '\'')
            {
                String(content, ref i);
                continue;
            }

            if (c is '{' or '[')
            {
                depth++;
            }
            else if (c is '}' or ']')
            {
                if (depth == 0)
                {
                    break;
                }

                depth--;
            }
            else if (c == ',' && depth == 0)
            {
                break;
            }

            i++;
        }

        return content[start..i].Trim();
    }

    private static string String(string content, ref int i)
    {
        var quote = content[i++];
        var text = new StringBuilder();
        while (i < content.Length && content[i] != quote)
        {
            if (content[i] == '\\' && i + 1 < content.Length)
            {
                i++;
            }

            text.Append(content[i++]);
        }

        i++;
        return text.ToString();
    }

    private static string Word(string content, ref int i)
    {
        var start = i;
        while (i < content.Length && (char.IsLetterOrDigit(content[i]) || content[i] is '_' or '$'))
        {
            i++;
        }

        return content[start..i];
    }

    /// <summary>Whitespace and comments.</summary>
    private static void Skip(string content, ref int i)
    {
        while (i < content.Length)
        {
            if (char.IsWhiteSpace(content[i]))
            {
                i++;
            }
            else if (content.AsSpan(i).StartsWith("//"))
            {
                while (i < content.Length && content[i] != '\n')
                {
                    i++;
                }
            }
            else if (content.AsSpan(i).StartsWith("/*"))
            {
                var end = content.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = end < 0 ? content.Length : end + 2;
            }
            else
            {
                return;
            }
        }
    }

    private static string Unquoted(string value) =>
        value.Length >= 2 && (value[0] == '"' && value[^1] == '"' || value[0] == '\'' && value[^1] == '\'') ? value[1..^1] : value;
}
