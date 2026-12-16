using System.Text.RegularExpressions;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Messaging;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScriptUi;

/// <summary>
/// What every TypeScript front-end reader shares, whatever its framework: bindings, names, files, the code a link starts in,
/// its units and what their calls reach, route records, and paths and routes. Nothing here knows a framework: Vue, React and a
/// later Angular reader each read their own components and routers with it.
/// </summary>
internal static class UiCode
{
    /// <summary>A binding the claim's vocabulary gives, when it isn't empty.</summary>
    public static string? Bound(ClaimContext context, string name) =>
        context.Claim.Bindings?.GetValueOrDefault(name) is { Length: > 0 } value ? value.Trim() : null;

    private static readonly string[] Extensions = [".ts", ".tsx", ".mts", ".cts", ".vue", ".js", ".jsx", ".mjs", ".cjs", ".md"];

    /// <summary>
    /// A file the TypeScript language reads: TypeScript, JavaScript or a Vue single-file component. A <c>.md</c> file is one
    /// where it declares code at all: the TypeScript reader reads Markdown only as the Vue components a Vite project compiles.
    /// </summary>
    public static bool IsTypeScript(string path) => Extensions.Any(x => path.EndsWith(x, StringComparison.OrdinalIgnoreCase));

    /// <summary>Code a TypeScript or JavaScript file declares.</summary>
    public static bool IsTypeScript(TypeNode? type) => type is not null && type.Files.Any(IsTypeScript);

    /// <summary>A name without case or separators, so <c>FilterSort</c>, <c>filterSort</c>, <c>filter-sort</c> and <c>filter_sort</c> are one.</summary>
    public static string Words(string name) => Regex.Replace(name, "[^A-Za-z0-9]", "").ToLowerInvariant();

    public static string Camel(string name) => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];

    public static string Kebab(string name) => Regex.Replace(name, "(?<=[a-z0-9])([A-Z])", "-$1").ToLowerInvariant();

    /// <summary>A path the model gives, relative to any root: slashes forward, no leading <c>./</c> or <c>/</c>.</summary>
    public static string Normalized(string path) => Regex.Replace(path.Trim().Replace('\\', '/'), @"^(\./)+|^/+", "");

    /// <summary>The file is the one a path from some root names: the same path, or one ending with it.</summary>
    public static bool Names(string file, string path) => file == path || file.EndsWith("/" + path, StringComparison.Ordinal);

    public static string Directory(string file) => file.Contains('/') ? file[..file.LastIndexOf('/')] : "";

    /// <summary>A file's name without its extensions: <c>cart</c> for <c>stores/cart.ts</c>, <c>client</c> for <c>client.d.ts</c>.</summary>
    public static string Stem(string file)
    {
        var name = file[(file.LastIndexOf('/') + 1)..];
        return name.Contains('.') ? name[..name.IndexOf('.')] : name;
    }

    /// <summary>A file's name without its last extension: <c>alert.service</c> for <c>services/alert.service.ts</c>.</summary>
    public static string Named(string file)
    {
        var name = file[(file.LastIndexOf('/') + 1)..];
        return name.Contains('.') ? name[..name.LastIndexOf('.')] : name;
    }

    /// <summary>
    /// Components a framework registers by a tag name rather than an import (Nuxt's <c>&lt;ModalDurationPicker&gt;</c> for
    /// <c>components/modal/DurationPicker.vue</c>), set on the graph by that framework's code reader.
    /// </summary>
    public sealed record RegisteredComponents(IReadOnlyDictionary<string, TypeNode> ByTag)
    {
        private readonly HashSet<TypeNode> _registered = [.. ByTag.Values];

        /// <summary>The framework registers the component, so only the tags it registers it under render it.</summary>
        public bool Holds(TypeNode component) => _registered.Contains(component);
    }

    /// <summary>The type's file imports a name itself, with an <c>import</c> it writes.</summary>
    private static bool Imports(CodeGraph code, TypeNode from, string name) =>
        code.Files.Where(x => from.Files.Contains(x.Path)).SelectMany(x => x.Imports)
            .Any(x => x.Module != "#imports" && (x.Alias ?? x.Target[(x.Target.LastIndexOf('.') + 1)..]) == name);

    /// <summary>Two routes are one, their parameters' names aside: <c>/{server?}/@{account}</c> and <c>/{s?}/@{a}</c>.</summary>
    public static bool SameRoute(string a, string b) => RouteShape(a) == RouteShape(b);

    private static string RouteShape(string route) =>
        string.Join("/", Segments(route).Select(x => Regex.Replace(x, @"\{(\*)?[^}?]*(\?)?\}", m => "{" + m.Groups[1].Value + m.Groups[2].Value + "}").ToLowerInvariant()));

    /// <summary>A framework registers the component under tags of its own (<see cref="RegisteredComponents"/>).</summary>
    public static bool Registered(CodeGraph code, TypeNode component) => code.Get<RegisteredComponents>()?.Holds(component) == true;

    /// <summary>
    /// The component a markup tag renders: what its name resolves to in the file when that is a component, else the one a
    /// framework registers under the tag, else the one component in scope of its name. A tag never renders a type, so an
    /// interface or alias of the component's name (<c>SearchResult</c>) isn't what it resolves to.
    /// </summary>
    public static TypeNode? ComponentOf(CodeGraph code, TypeRefNode tag, TypeNode from)
    {
        var registry = code.Get<RegisteredComponents>();
        if (registry?.ByTag.GetValueOrDefault(tag.Name) is { } registered)
        {
            return registered;
        }

        if (code.TypeFor(tag, from) is { Kind: "component" } resolved && (registry?.Holds(resolved) != true || Imports(code, from, tag.Name)))
        {
            return resolved;
        }

        // A component the framework registers under its own tags isn't rendered by its bare name (Nuxt's <DurationPicker> for
        // components/modal/DurationPicker.vue renders nothing).
        return code.TypesNamed(tag.Name).Where(x => x.Kind == "component" && registry?.Holds(x) != true).ToList() is [var only] ? only : null;
    }

    /// <summary>
    /// The code's own function a name in a file calls: a member of the file's own type, else the function an import binds the
    /// name to (an <c>import</c> the file writes, or one its framework makes for it, as Nuxt's auto-imports are).
    /// </summary>
    public static (TypeNode Type, MemberNode Member)? FunctionNamed(CodeGraph code, FileNode file, TypeNode owner, string name)
    {
        if (owner.Members.FirstOrDefault(x => x.Name == name && x.Kind == "method") is { } own)
        {
            return (owner, own);
        }

        foreach (var import in file.Imports.Where(x => !x.TypeOnly && !x.Wildcard && x.File is not null))
        {
            var imported = import.Target[(import.Target.LastIndexOf('.') + 1)..];
            if ((import.Alias ?? imported) != name)
            {
                continue;
            }

            var module = code.Types.FirstOrDefault(x => x.Kind is "module" or "component" && x.Files.Contains(import.File!));
            if (module?.Members.FirstOrDefault(x => x.Name == imported && x.Kind == "method") is { } member)
            {
                return (module, member);
            }
        }

        return null;
    }

    /// <summary>The element's designer folders, outermost first: the elements it sits in.</summary>
    public static IReadOnlyList<string> Folders(IElement element)
    {
        var folders = new List<string>();
        for (var parent = element.ParentElement; parent is not null; parent = parent.ParentElement)
        {
            folders.Insert(0, parent.Name);
        }

        return folders;
    }

    /// <summary>The directory ends with the folders, each compared without case or separators.</summary>
    public static bool EndsWith(string directory, IReadOnlyList<string> folders)
    {
        var parts = directory.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return folders.Count <= parts.Length && folders.Select((x, i) => Words(x) == Words(parts[parts.Length - folders.Count + i])).All(x => x);
    }

    public static FileNode? FileOf(CodeGraph code, string path) => code.Files.FirstOrDefault(x => x.Path == path);

    /// <summary>
    /// The element in whose code a link starts, and the code: the element itself, or the nearest element holding it that a
    /// <c>type.exists</c> claim located (a component operation's or a region's component).
    /// </summary>
    public static (IElement Element, TypeNode Type)? CodeOf(ClaimContext context, IElement? element)
    {
        for (var current = element; current is not null; current = current.ParentElement)
        {
            if (context.TypeOf(current) is { } type)
            {
                return (current, type);
            }
        }

        return null;
    }

    /// <summary>
    /// Every unit of code in a file: its types' members, their field initializers, and what it runs when it loads (a
    /// component's <c>&lt;script setup&gt;</c>).
    /// </summary>
    public static IEnumerable<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> Units(CodeGraph code, FileNode file)
    {
        var owner = code.Types.FirstOrDefault(x => x.Files.Contains(file.Path) && x.Kind is "component" or "module");
        foreach (var type in code.Types.Where(x => x.Files.Contains(file.Path)))
        {
            foreach (var unit in MemberUnits(type))
            {
                yield return unit;
            }
        }

        if (file.TopLevel is { } top && owner is not null)
        {
            yield return (owner, null, top);
        }
    }

    /// <summary>
    /// A type's own code: each member's body, and each field's initializer as a unit of its own, as the class runs it when it is
    /// made (<c>ordersResource = this.api.getOrdersResource(page)</c>, <c>form = form(model, { action: async () =&gt; ... })</c>,
    /// <c>tips = new TipRotation()</c>): the calls it makes and the instances it creates, those in the functions it holds
    /// included (an AngularJS directive class's <c>controller = ["$scope", ($scope) =&gt; { $scope.start = new StartPage(); }]</c>).
    /// </summary>
    public static IEnumerable<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> MemberUnits(TypeNode type)
    {
        foreach (var member in type.Members)
        {
            if (member.Body is not null)
            {
                yield return (type, member, member.Body);
            }
            else if (member is { Kind: "field" or "property", Value: { } value }
                     && (CallsIn(value).ToList(), CreationsIn(value, 0).Distinct().ToList()) is var (calls, creations) && calls.Count + creations.Count > 0)
            {
                yield return (type, member, new FunctionNode { Calls = calls, Creations = creations, Text = value.Text, At = value.At });
            }
        }
    }

    /// <summary>The instances a value creates, at any depth, as <see cref="CallsIn(ValueNode)"/> reads its calls.</summary>
    private static IEnumerable<CreationNode> CreationsIn(ValueNode value, int depth)
    {
        if (depth > 16)
        {
            return [];
        }

        return value.Creations
            .Concat(value.Call?.Arguments.SelectMany(x => CreationsIn(x, depth + 1)) ?? [])
            .Concat(value.Function?.Creations ?? [])
            .Concat(value.Members.Select(x => x.Value).Concat(value.Items).SelectMany(x => CreationsIn(x, depth + 1)));
    }

    /// <summary>The calls a value makes, at any depth: its own, its arguments', its members' and items', and those of a function it is.</summary>
    public static IEnumerable<CallNode> CallsIn(ValueNode value) => CallsIn(value, 0).Distinct();

    private static IEnumerable<CallNode> CallsIn(ValueNode value, int depth)
    {
        if (depth > 16)
        {
            yield break;
        }

        if (value.Call is { } call)
        {
            yield return call;
            foreach (var inner in call.Arguments.SelectMany(x => CallsIn(x, depth + 1)))
            {
                yield return inner;
            }
        }

        foreach (var inner in value.Function?.Calls ?? [])
        {
            yield return inner;
        }

        foreach (var inner in value.Members.Select(x => x.Value).Concat(value.Items).SelectMany(x => CallsIn(x, depth + 1)))
        {
            yield return inner;
        }
    }

    /// <summary>Every element of the file's markup, at any depth.</summary>
    public static IEnumerable<MarkupNode> Markup(FileNode file) => file.Markup.SelectMany(x => x.DescendantsAndSelf());

    /// <summary>The code's own methods a call runs: the function it reaches (a module's <c>request</c> helper), else the implementations the engine finds for it.</summary>
    public static IEnumerable<(TypeNode Type, MemberNode Member)> Reached(CodeGraph code, TypeNode from, CallNode call) =>
        call.Target is { Member.Body: not null } target ? [(target.Type, target.Member)] : MessageCode.Bodies(code, from, call).Select(x => (x.Type, x.Member));

    /// <summary>
    /// A route record: an object with a <c>path</c> and what it mounts, wherever the code writes one (an exported <c>routes</c>
    /// array, <c>createRouter({ routes: [...] })</c>, <c>createBrowserRouter([...])</c>), its path joined to its parents' for a
    /// record in another's <c>children</c>. An index record (<c>index: true</c>) has its parent's path.
    /// </summary>
    /// <param name="Component">The component it mounts, when the code names one in scope.</param>
    /// <param name="Value">The record.</param>
    /// <param name="Props">What a record's <c>props</c> gives, as written.</param>
    /// <param name="At">Where the record is.</param>
    /// <param name="Parent">It has child routes, so what it mounts hosts theirs: a layout's route.</param>
    /// <param name="Name">The route's name, which a link can name it by (vue-router's <c>{ name: 'status' }</c>).</param>
    public sealed record RouteRecord(string Path, TypeNode? Component, ValueNode? Value, string? Props, Span At, bool Parent = false, string? Name = null);

    /// <summary>
    /// Every route record of objects in the code, read once per router and kept on the graph.
    /// </summary>
    /// <param name="router">The router's name, which the records are kept by.</param>
    /// <param name="mounts">What a record mounts: the value of the member that names its component, if it has one.</param>
    public static IReadOnlyList<RouteRecord> Records(CodeGraph code, string router, Func<ValueNode, (TypeNode? Component, bool Mounts)> mounts)
    {
        if (code.Get<RouteRecords>() is not { } cache)
        {
            code.Set(cache = new RouteRecords());
        }

        if (cache.ByRouter.TryGetValue(router, out var cached))
        {
            return cached;
        }

        var records = new List<RouteRecord>();
        var seen = new HashSet<ValueNode>();
        var roots = code.Types.SelectMany(x => x.Members)
            .SelectMany(x => (x.Value is { } value ? [value] : Array.Empty<ValueNode>()).Concat(x.Calls.SelectMany(c => c.Arguments)))
            .Concat(code.Files.SelectMany(x => x.TopLevel?.Calls ?? []).SelectMany(x => x.Arguments))
            .ToList();
        foreach (var root in roots)
        {
            Walk(root, "");
        }

        cache.ByRouter[router] = records;
        return records;

        void Walk(ValueNode value, string parent)
        {
            if (!seen.Add(value))
            {
                return;
            }

            // A path the code computes (ROUTES.cart) is the string it evaluates to, each part it can't a hole.
            var path = value.Members.FirstOrDefault(x => x.Member == "path")?.Value is { } given ? Text(code.StringOf(given)) ?? Hole.ToString() : null;
            var index = value.Members.Any(x => x.Member == "index" && x.Value.Literal is { Kind: "boolean", Value: "true" });
            var full = path is null ? parent : Joined(parent, path);
            if (path is not null || index)
            {
                var (component, mounted) = mounts(value);
                if (mounted)
                {
                    records.Add(new RouteRecord(full.Length == 0 ? "/" : full, component, value, value.Members.FirstOrDefault(x => x.Member == "props")?.Value.Text, value.At,
                        value.Members.Any(x => x.Member == "children" && x.Value.Items.Count > 0),
                        value.Members.FirstOrDefault(x => x.Member == "name")?.Value is { } name ? Text(code.StringOf(name)) : null));
                }
            }

            foreach (var item in value.Items)
            {
                Walk(item, parent);
            }

            foreach (var member in value.Members)
            {
                Walk(member.Value, member.Member == "children" ? full : parent);
            }
        }
    }

    private sealed class RouteRecords
    {
        public Dictionary<string, IReadOnlyList<RouteRecord>> ByRouter { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>A child route's path under its parent's: an absolute child path is its own, a relative one is joined.</summary>
    public static string Joined(string parent, string path) => path.StartsWith('/') ? path : path.Length == 0 ? parent : $"{parent.TrimEnd('/')}/{path}";

    /// <summary>
    /// The component a name or a lazy import stands for: an imported name, a type of that name, or
    /// <c>() =&gt; import('./X.vue')</c>'s file's component (any component its file declares), the import resolved as a static
    /// one is (<see cref="FileLoaded"/>).
    /// </summary>
    public static TypeNode? ComponentNamed(CodeGraph code, string file, string text)
    {
        var from = FileOf(code, file);
        if (Regex.Match(text, @"import\(\s*['""`]([^'""`]+)['""`]\s*\)") is { Success: true } lazy && from is not null)
        {
            if (FileLoaded(code, from.Path, lazy.Groups[1].Value) is not { } target)
            {
                return null;
            }

            var components = code.Types.Where(x => x.Kind == "component" && x.Files.Contains(target)).ToList();
            // A file's default export, when it declares several.
            return components.Count > 1 ? components.FirstOrDefault(x => x.Name == Stem(target)) ?? components[0] : components.FirstOrDefault();
        }

        if (!Regex.IsMatch(text, @"^\w+$"))
        {
            return null;
        }

        if (from?.Imports.FirstOrDefault(x => x.Alias == text || x.Alias is null && x.Target.EndsWith("." + text, StringComparison.Ordinal)) is { File: { } imported } import)
        {
            var name = import.Target[(import.Target.LastIndexOf('.') + 1)..];
            var components = code.Types.Where(x => x.Kind == "component" && x.Files.Contains(imported)).ToList();
            return components.FirstOrDefault(x => x.Name == name) ?? (components.Count == 1 ? components[0] : null);
        }

        return code.Types.Where(x => x.Kind == "component" && x.Name == text).ToList() is [var only] ? only : null;
    }

    /// <summary>
    /// <c>member.type</c> of a page's Property the router gives it, where the page reads it rather than declares it (Angular's
    /// <c>paramMap.get('id')</c>, react-router's <c>useParams()</c>): the router gives every route and query value as text, so
    /// it is a <c>string</c>, compared with the model's type as a declared member's is. Null when the Property has no type.
    /// </summary>
    public static ClaimReading? RouterGivenType(ClaimContext context, string component, Span at)
    {
        if (context.ExpectedValue is not ITypeReference model)
        {
            return null;
        }

        var text = new TypeRefNode { Text = "string", Name = "string", QualifiedName = "string", Language = TypeScriptLanguage.LanguageName };
        return context.TypeMatches(model, text)
            ? ClaimReading.Compared("string", at, true)
            : ClaimReading.Compared("string", at, false,
                $"`{component}.{context.Element.Name}` type: model `{context.Expected}`, code `string`. The page reads it from its route, which gives every route and query value as text. Type the Property `string`, or read it into a member that converts it.");
    }

    /// <summary>
    /// <c>member.nullable</c> of a page's Property the router gives it, where the page reads it rather than declares it: a query
    /// value can be left out of the URL, so it may be missing; a route parameter is there on every route that has it, so it is
    /// never missing only when every route showing the page has it, and not as an optional one (<c>:id?</c>). The routes are
    /// the router's paths that show the page, in its own syntax (<c>/users/:id</c>).
    /// </summary>
    /// <summary>A route parameter as the model writes it, anywhere in a segment: its name, then <c>?</c> when optional.</summary>
    private static readonly Regex RouteParameter = new(@"\{\*?(\w+)(\?)?(?::[^}]*)?\}", RegexOptions.Compiled);

    public static ClaimReading RouterGivenNullable(ClaimContext context, string component, Span at, bool query, IReadOnlyCollection<string> routes)
    {
        var name = context.Element.Name;
        // A route has the parameter where {name} or :name is anywhere in a segment: ui-router joins a child's URL onto its
        // parent's as written, so /tabs/{tabId} and changes-review are /tabs/{tabId}changes-review.
        List<string> without = query ? [] : routes.Where(x => !RouteParameter.Matches(ModelRoute(x)).Any(m => m.Groups[2].Value != "?" && Words(m.Groups[1].Value) == Words(name))).ToList();
        var nullable = query || routes.Count == 0 || without.Count > 0;
        var actual = nullable ? "true" : "false";
        if (actual == context.Expected)
        {
            return ClaimReading.Compared(actual, at, true);
        }

        var why = query
            ? "a query value can be left out of the URL"
            : routes.Count == 0
                ? "no route the code states shows the page, so nothing says the router always gives it"
                : nullable
                    ? $"the page is also shown at `{without[0]}`, which has no `:{Camel(name)}`"
                    : $"every route showing the page has `:{Camel(name)}`, so the router always gives it";
        return ClaimReading.Compared(actual, at, false,
            $"`{component}.{name}` nullable: model `{context.Expected}`, code `{actual}`. The page reads it from its route, and {why}. {(nullable ? "Make the Property nullable" : "Make the Property not nullable")}, or change the routes.");
    }

    /// <summary>
    /// The in-scope file a lazy <c>import('...')</c> from a file loads, resolved as the TypeScript reader resolves the file's
    /// <c>import</c> statements: relative, or through its <c>tsconfig.json</c> <c>paths</c> and <c>baseUrl</c>
    /// (<c>import('@features/dashboard/dashboard')</c>). Null for a package's module or a file out of scope.
    /// </summary>
    public static string? FileLoaded(CodeGraph code, string from, string specifier) => TypeScriptSyntax.Of(code)?.Resolve(from, specifier);

    /// <summary>A relative module path from a file: <c>./pages/Cart.vue</c> from <c>src/router.ts</c> is <c>src/pages/Cart.vue</c>.</summary>
    public static string Resolve(string from, string module)
    {
        var parts = Directory(from).Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        foreach (var part in module.Split('/'))
        {
            if (part == "..")
            {
                if (parts.Count > 0)
                {
                    parts.RemoveAt(parts.Count - 1);
                }
            }
            else if (part is not ("." or ""))
            {
                parts.Add(part);
            }
        }

        return string.Join("/", parts);
    }

    /// <summary>
    /// A router's path syntax as the model writes routes: <c>/products/:id</c> is <c>/products/{id}</c>, <c>:id?</c>
    /// <c>{id?}</c>, a custom regex dropped. vue-router and react-router write a parameter alike.
    /// </summary>
    public static string ModelRoute(string path) =>
        Regex.Replace(path, @":(\w+)(\([^)]*\))?([?*+])?", m =>
            m.Groups[2].Value.Contains(".*", StringComparison.Ordinal) || m.Groups[3].Value is "*" or "+" ? $"{{*{m.Groups[1].Value}}}"
            : m.Groups[3].Value == "?" ? $"{{{m.Groups[1].Value}?}}"
            : $"{{{m.Groups[1].Value}}}");

    /// <summary>
    /// The route's segments as patterns: a parameter (<c>{id}</c>, <c>:id</c>) stands for any one segment, a catch-all
    /// (<c>{*slug}</c>) for whatever segments are left, a literal segment for itself without case.
    /// </summary>
    public static bool Matches(string path, string route)
    {
        var actual = Segments(path);
        var expected = Segments(route);
        for (var i = 0; i < expected.Count; i++)
        {
            if (expected[i].StartsWith("{*", StringComparison.Ordinal) && i == expected.Count - 1)
            {
                return true;
            }

            if (i >= actual.Count)
            {
                return false;
            }

            var (a, e) = (actual[i], expected[i]);
            if (!(IsParameter(e) || IsParameter(a) || string.Equals(a, e, StringComparison.OrdinalIgnoreCase) || Http.HttpExtension.TemplateSegmentMatches(e, a)))
            {
                return false;
            }
        }

        return actual.Count == expected.Count;
    }

    public const char Hole = '\u0001';

    private static bool IsParameter(string segment) => segment.StartsWith('{') || segment.StartsWith(':') || segment.Contains(Hole);

    private static List<string> Segments(string path) => path.Split('?', '#')[0].Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();

    /// <summary>
    /// A router's commands as a path (Angular's <c>['/pizzerias', pizzeria.id, 'edit']</c>): each segment's text joined by
    /// <c>/</c>, a value the code computes a <see cref="Hole"/>, a segment holding slashes as written.
    /// </summary>
    public static string Commands(CodeGraph code, IReadOnlyList<ValueNode> segments) => Commands(code, segments, []);

    /// <summary>As <see cref="Commands(CodeGraph, IReadOnlyList{ValueNode})"/>, the segments read through the calls that lead to them, outermost first.</summary>
    public static string Commands(CodeGraph code, IReadOnlyList<ValueNode> segments, IReadOnlyList<CallNode> through)
    {
        // A segment the code builds with values in it (POKEMON_URLS.detail(id), `/pokemon/${id}`) keeps its text, each value a hole.
        var parts = segments.Select(x => Text(through.Count == 0 ? code.StringOf(x) : code.StringOf(x, through)) is { } text && text.Any(c => c != Hole) ? text : Hole.ToString()).ToList();
        var joined = string.Join("/", parts.Select((x, i) => i == 0 ? x.TrimEnd('/') : x.Trim('/')));
        return joined.Length == 0 ? "/" : joined;
    }

    /// <summary>A string value as text, each value the code computes a <see cref="Hole"/>; null when it isn't a string.</summary>
    public static string? Text(LiteralNode? literal) => literal switch
    {
        { Kind: "string", Value: { } text } => text,
        { Kind: "interpolated" } => string.Concat(literal.Parts.Select(x => x.Literal is { Kind: "string", Value: { } part } ? part : Hole.ToString())),
        _ => null
    };

    /// <summary>A path with its holes shown as the values they are: <c>/orders/{id}</c> for <c>`/orders/${encodeURIComponent(id)}`</c>.</summary>
    public static string Shown(LiteralNode literal) => literal.Kind == "string"
        ? literal.Value ?? ""
        : string.Concat(literal.Parts.Select(x => x.Literal is { Kind: "string", Value: { } part } ? part : $"{{{HoleName(x.Text)}}}"));

    private static string HoleName(string text) =>
        Regex.Match(text.Trim(), @"(\w+)\s*\)?\s*$") is { Success: true } name ? name.Groups[1].Value : "…";

    /// <summary>
    /// A string written in a template's code: <c>'/cart'</c>, or a template literal with its <c>${...}</c> as holes; null for
    /// anything else.
    /// </summary>
    public static string? Written(string expression)
    {
        var text = expression.Trim();
        if (text.Length < 2 || text[0] != text[^1] || text[0] is not ('\'' or '"' or '`'))
        {
            return null;
        }

        var inner = text[1..^1];
        return text[0] == '`' ? Regex.Replace(inner, @"\$\{[^}]*\}", Hole.ToString()) : inner;
    }
}
