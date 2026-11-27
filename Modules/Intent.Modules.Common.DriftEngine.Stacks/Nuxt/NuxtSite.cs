using System.Text;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScriptUi;

namespace Intent.Modules.Common.DriftEngine.Stacks.Nuxt;

/// <summary>
/// What a Nuxt app's folders say of its front end, as Nuxt reads them: each <c>.vue</c> file under <c>pages/</c> is a page with
/// the routes its path gives (<c>[id]</c> a parameter, <c>[[server]]</c> an optional one, <c>[...slug]</c> a catch-all,
/// <c>@[account]</c> text around one, <c>index</c> and <c>(group)</c> adding nothing), unless <c>definePageMeta</c> gives its
/// <c>path</c>, plus its <c>alias</c>es, named by <c>definePageMeta</c>'s <c>name</c> or Nuxt's own; a page with a folder of its
/// name holds those pages as its children. <c>layouts/</c> holds layouts. Each component under <c>components/</c> is registered
/// by its folders and name (<c>&lt;ModalDurationPicker&gt;</c> for <c>components/modal/DurationPicker.vue</c>, also
/// <c>Lazy</c>-prefixed, <c>.client</c> and <c>.server</c> dropped).
/// </summary>
internal sealed class NuxtSite
{
    private NuxtSite(IReadOnlyList<UiCode.RouteRecord> records, IReadOnlyList<NuxtPage> pages, IReadOnlyDictionary<string, TypeNode> components,
        IReadOnlySet<string> layouts, IReadOnlySet<string> errorPages, IReadOnlySet<NuxtProject> guarded)
    {
        Records = records;
        Pages = pages;
        Components = components;
        Layouts = layouts;
        ErrorPages = errorPages;
        Guarded = guarded;
    }

    /// <summary>Every page's routes, as vue-router route records.</summary>
    public IReadOnlyList<UiCode.RouteRecord> Records { get; }

    public IReadOnlyList<NuxtPage> Pages { get; }

    /// <summary>The components Nuxt registers, by each tag it registers them under.</summary>
    public IReadOnlyDictionary<string, TypeNode> Components { get; }

    /// <summary>The files under a <c>layouts/</c> folder.</summary>
    public IReadOnlySet<string> Layouts { get; }

    /// <summary>The apps' <c>error.vue</c> files: the page Nuxt shows for an error, on no route.</summary>
    public IReadOnlySet<string> ErrorPages { get; }

    /// <summary>The apps with global route middleware (<c>middleware/*.global.ts</c>), which runs before every page.</summary>
    public IReadOnlySet<NuxtProject> Guarded { get; }

    public static NuxtSite? Of(CodeGraph code)
    {
        if (code.Get<NuxtSite>() is { } site)
        {
            return site;
        }

        if (NuxtProjects.Of(code)?.All.Where(x => x.IsNuxt).ToList() is not { Count: > 0 } apps)
        {
            return null;
        }

        code.Set(site = Read(code, apps));
        return site;
    }

    private static NuxtSite Read(CodeGraph code, IReadOnlyList<NuxtProject> apps)
    {
        var records = new List<UiCode.RouteRecord>();
        var pages = new List<NuxtPage>();
        var components = new Dictionary<string, TypeNode>(StringComparer.Ordinal);
        var layouts = new HashSet<string>(StringComparer.Ordinal);
        var errors = new HashSet<string>(StringComparer.Ordinal);
        var guarded = new HashSet<NuxtProject>();
        var vue = code.Types.Where(x => x.Kind == "component" && x.Files.Any(f => f.EndsWith(".vue", StringComparison.OrdinalIgnoreCase))).ToList();
        foreach (var app in apps)
        {
            var folder = app.Source.Length == 0 ? "" : app.Source + "/";
            TypeNode? Component(string file) => vue.FirstOrDefault(x => x.Files.Contains(file));

            var files = code.Files.Select(x => x.Path).Where(app.Holds).ToList();
            foreach (var file in files.Where(x => x.StartsWith(folder + "pages/", StringComparison.Ordinal) && x.EndsWith(".vue", StringComparison.OrdinalIgnoreCase)))
            {
                if (Component(file) is not { } component)
                {
                    continue;
                }

                var page = Page(code, file, file[(folder + "pages/").Length..^".vue".Length], component, files);
                pages.Add(page);
                records.AddRange(page.Routes.Select(x => new UiCode.RouteRecord(x, component, null, null, component.At, page.Parent, page.Name)));
            }

            layouts.UnionWith(files.Where(x => x.StartsWith(folder + "layouts/", StringComparison.Ordinal) && x.EndsWith(".vue", StringComparison.OrdinalIgnoreCase)));
            errors.UnionWith(files.Where(x => x == folder + "error.vue"));
            if (files.Any(x => x.StartsWith(folder + "middleware/", StringComparison.Ordinal) && x.Contains(".global.", StringComparison.Ordinal)))
            {
                guarded.Add(app);
            }

            foreach (var file in files.Where(x => x.StartsWith(folder + "components/", StringComparison.Ordinal) && x.EndsWith(".vue", StringComparison.OrdinalIgnoreCase)))
            {
                if (Component(file) is not { } component)
                {
                    continue;
                }

                var name = Registered(file[(folder + "components/").Length..^".vue".Length]);
                components.TryAdd(name, component);
                components.TryAdd("Lazy" + name, component);
            }
        }

        return new NuxtSite(records, pages, components, layouts, errors, guarded);
    }

    /// <summary>A page and its routes, from its path under <c>pages/</c> and what its <c>definePageMeta</c> says.</summary>
    private static NuxtPage Page(CodeGraph code, string file, string relative, TypeNode component, IReadOnlyList<string> files)
    {
        var segments = relative.Split('/').Where(x => !(x.StartsWith('(') && x.EndsWith(')'))).ToList();
        var meta = TypeScriptSyntax.Of(code)?.Trees.GetValueOrDefault(file)?.Root.Descendants()
            .FirstOrDefault(x => x.Is("CallExpression") && x["expression"]?.Value == "definePageMeta")?.List("arguments").FirstOrDefault();
        var routes = Property(meta, "path") is { } path && StringOf(path) is { } written
            ? Variants(written)
            : Variants("/" + string.Join("/", segments.Where(x => x != "index").Select(Segment)));
        foreach (var alias in Property(meta, "alias") is { } aliases ? (aliases.Is("ArrayLiteralExpression") ? aliases.List("elements") : [aliases]) : [])
        {
            if (StringOf(alias) is { } text)
            {
                routes.AddRange(Variants(text));
            }
        }

        var middleware = Property(meta, "middleware") is { } given
            ? (given.Is("ArrayLiteralExpression") ? given.List("elements") : [given]).Select(x => StringOf(x) ?? x.Source).ToList()
            : [];
        var name = Property(meta, "name") is { } named && StringOf(named) is { } explicitName ? explicitName : DefaultName(segments);
        var children = relative + "/";
        var parent = files.Any(x => x.EndsWith(".vue", StringComparison.OrdinalIgnoreCase) && x.Contains("/pages/" + children, StringComparison.Ordinal));
        return new NuxtPage(file, component, name, routes.Distinct().ToList(), middleware, parent);
    }

    /// <summary>A file's segment in vue-router's syntax: <c>[id]</c> is <c>:id</c>, <c>[[id]]</c> <c>:id?</c>, <c>[...slug]</c> <c>:slug(.*)*</c>.</summary>
    private static string Segment(string segment)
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
            text.Append(inner.StartsWith("...", StringComparison.Ordinal) ? $":{inner[3..]}(.*)*" : optional ? $":{inner}?" : $":{inner}");
            i = close + (optional ? 2 : 1);
        }

        return text.ToString();
    }

    /// <summary>
    /// A route, and where it has an optional parameter alone in a segment, the routes it stands for without and with it, as
    /// a model may state either: <c>/:server?/@:account</c> is also <c>/@:account</c> and <c>/:server/@:account</c>.
    /// </summary>
    private static List<string> Variants(string route)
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

    /// <summary>Nuxt's own name for a page: its segments without brackets, joined with <c>-</c>, a last <c>index</c> dropped.</summary>
    private static string DefaultName(IReadOnlyList<string> segments)
    {
        var names = segments.Select(x => x.Replace("[", "").Replace("]", "").Replace("...", "")).ToList();
        if (names.Count > 1 && names[^1] == "index")
        {
            names.RemoveAt(names.Count - 1);
        }

        return string.Join("-", names.Where(x => x != "index").DefaultIfEmpty("index"));
    }

    /// <summary>
    /// The name Nuxt registers a component under: its folders under <c>components/</c> then its file name, in Pascal case, a
    /// folder's words dropped where the file name starts with them (<c>modal/ModalConfirm.vue</c> is <c>ModalConfirm</c>), and a
    /// <c>.client</c> or <c>.server</c> suffix dropped.
    /// </summary>
    internal static string Registered(string relative)
    {
        var parts = relative.Split('/');
        var file = parts[^1];
        foreach (var suffix in new[] { ".client", ".server" })
        {
            if (file.EndsWith(suffix, StringComparison.Ordinal))
            {
                file = file[..^suffix.Length];
            }
        }

        var prefix = parts[..^1].SelectMany(Words).ToList();
        var own = Words(file).ToList();
        var ownText = string.Join("/", own.Select(x => x.ToLowerInvariant()));
        var keep = prefix.Count;
        for (var index = prefix.Count - 1; index >= 0; index--)
        {
            var tail = string.Join("/", prefix.Skip(index).Select(x => x.ToLowerInvariant()));
            if (ownText == tail || ownText.StartsWith(tail + "/", StringComparison.Ordinal))
            {
                keep = index;
            }
        }

        return string.Concat(prefix.Take(keep).Concat(own).Select(x => char.ToUpperInvariant(x[0]) + x[1..]));
    }

    /// <summary>A name's words: split at <c>-</c>, <c>_</c> and <c>.</c>, and where a capital follows a lower-case letter or digit.</summary>
    private static IEnumerable<string> Words(string name)
    {
        var word = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (c is '-' or '_' or '.')
            {
                if (word.Length > 0)
                {
                    yield return word.ToString();
                    word.Clear();
                }

                continue;
            }

            if (char.IsUpper(c) && word.Length > 0 && (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1])))
            {
                yield return word.ToString();
                word.Clear();
            }

            word.Append(c);
        }

        if (word.Length > 0)
        {
            yield return word.ToString();
        }
    }

    private static TypeScriptNode? Property(TypeScriptNode? literal, string name) =>
        literal?.Is("ObjectLiteralExpression") == true
            ? literal.List("properties").FirstOrDefault(x => x.Is("PropertyAssignment") && x["name"]?.Value == name)?["initializer"]
            : null;

    private static string? StringOf(TypeScriptNode? node) => node?.Kind is "StringLiteral" or "NoSubstitutionTemplateLiteral" ? node.Value : null;
}

/// <summary>A Nuxt page: its file and component, its route name, routes (vue-router's syntax), route middleware, and whether it holds child pages.</summary>
internal sealed record NuxtPage(string File, TypeNode Component, string Name, IReadOnlyList<string> Routes, IReadOnlyList<string> Middleware, bool Parent);
