using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScriptUi;

namespace Intent.Modules.Common.DriftEngine.Stacks.Vue;

/// <summary>
/// Reads the User Interface claims (the <c>intent.ui</c> pack's kinds) of a Vue front end's components: single-file
/// components and vue-router's route records. It reads the claims, never the designer: an element is the code its
/// <c>type.exists</c> claim located, and the vocabulary's bindings say what kind of code that is. So the standard designer and a
/// house designer whose pack claims the same kinds with the same bindings are read alike. It answers only for <c>.vue</c>
/// components; stores, modules and proxies, which any TypeScript front end writes alike, are <c>intent.typescript.ui</c>'s.
/// </summary>
public sealed class VueExtension : IDriftExtension
{
    public string Id => "intent.vue";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["typescript", "vue-markdown"];

    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new Components(), new Members(), new VueLinks(), new VueRegions()];
}

/// <summary>
/// A Vue component's placement points (<see cref="MarkupRegions"/>): its template's <c>&lt;slot&gt;</c>s and
/// <c>&lt;RouterView&gt;</c>s, each named by its <c>name</c>; a bare <c>&lt;slot /&gt;</c> or <c>&lt;RouterView /&gt;</c> is the
/// default one, which the template doesn't name, and a bound <c>:name</c> is computed.
/// </summary>
internal sealed class VueRegions : MarkupRegions
{
    protected override string Written => "<slot name=\"{0}\" />";

    protected override bool Answers(TypeNode type) => VueCode.IsVue(type);

    protected override IReadOnlyList<Outlet> Outlets(CodeGraph code, TypeNode type) =>
        code.MarkupOf(type)
            .Where(x => x.Tag == "slot" || VueCode.IsRouterView(x))
            .Select(x => new Outlet(
                x.Attributes.Any(a => a is { Directive: "bind", Argument: "name" }) ? UiCode.Hole.ToString()
                : x.Attributes.FirstOrDefault(a => a is { Directive: null, Name: "name" })?.Value is { Length: > 0 } name ? name : null,
                x.At))
            .ToList();
}

/// <summary>What the Vue readers share: what a Vue component is, and vue-router's records.</summary>
internal static class VueCode
{
    /// <summary>
    /// A Vue single-file component: a <c>.vue</c> file's, or a Markdown file's that a Vite project compiles into one (the
    /// TypeScript reader reads a <c>.md</c> file as a component only then).
    /// </summary>
    public static bool IsVue(TypeNode? type) => type is { Kind: "component" }
                                                && type.Files.Any(x => x.EndsWith(".vue", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".md", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// vue-router's route records: an object with a <c>path</c> and a <c>component</c>, wherever the code writes one. Its
    /// component is the type the name resolves to, or a lazily imported file's. A Nuxt app's pages are records too, the ones
    /// its <c>pages/</c> folder gives (<see cref="Nuxt.NuxtSite"/>), and so are the pages vue-router's file-based routing
    /// gives a Vite app (<see cref="VueFileRoutes"/>).
    /// </summary>
    public static IReadOnlyList<UiCode.RouteRecord> Records(CodeGraph code)
    {
        var records = UiCode.Records(code, "vue-router", record =>
            record.Members.FirstOrDefault(x => x.Member == "component")?.Value is { } component
                ? (UiCode.ComponentNamed(code, component.At.File, component.Text), true)
                : (null, false));
        var nuxt = Nuxt.NuxtSite.Of(code)?.Records ?? [];
        var files = VueFileRoutes.Of(code)?.Records ?? [];
        return nuxt.Count + files.Count == 0 ? records : [.. records, .. nuxt, .. files];
    }

    /// <summary>Where the router renders the page its route matches: vue-router's <c>&lt;RouterView&gt;</c>, Nuxt's <c>&lt;NuxtPage&gt;</c>.</summary>
    public static bool IsRouterView(MarkupNode node) => node.Tag is "RouterView" or "router-view" or "NuxtPage" or "nuxt-page";

    /// <summary>
    /// The router view a component's own markup holds, else one a component it renders holds, through up to four levels: a
    /// layout split into parts renders the router view in one of them (a layout's <c>&lt;LayoutContent&gt;</c>, whose
    /// <c>content.vue</c> holds it). Null when its tree holds none.
    /// </summary>
    public static MarkupNode? HostedRouterView(CodeGraph code, TypeNode component) => Hosted(code, component, 0, []);

    private static MarkupNode? Hosted(CodeGraph code, TypeNode component, int depth, HashSet<TypeNode> seen)
    {
        if (depth > 4 || !seen.Add(component))
        {
            return null;
        }

        var markup = code.MarkupOf(component).SelectMany(x => x.DescendantsAndSelf()).ToList();
        if (markup.FirstOrDefault(IsRouterView) is { } own)
        {
            return own;
        }

        foreach (var tag in markup.Where(x => x.Component is not null))
        {
            if (UiCode.ComponentOf(code, tag.Component!, component) is { } child && child != component && IsVue(child) && Hosted(code, child, depth + 1, seen) is not null)
            {
                return tag;
            }
        }

        return null;
    }

    /// <summary>Where another Vue component renders this one: the first tag of another component's markup that resolves to it.</summary>
    public static MarkupNode? RenderedBy(CodeGraph code, TypeNode component)
    {
        if (code.Get<Renderings>() is not { } renderings)
        {
            renderings = new Renderings();
            foreach (var type in code.Types.Where(IsVue))
            {
                foreach (var tag in code.MarkupOf(type).SelectMany(x => x.DescendantsAndSelf()).Where(x => x.Component is not null))
                {
                    if (UiCode.ComponentOf(code, tag.Component!, type) is { } rendered && rendered != type)
                    {
                        renderings.ByComponent.TryAdd(rendered, tag);
                    }
                }
            }

            code.Set(renderings);
        }

        return renderings.ByComponent.GetValueOrDefault(component);
    }

    private sealed class Renderings
    {
        public Dictionary<TypeNode, MarkupNode> ByComponent { get; } = [];
    }
}

/// <summary>What a Vue component is (a page its route record mounts, a layout hosting a <c>&lt;RouterView&gt;</c>), a page's routes and title, and its security.</summary>
internal sealed class Components : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["component.kind", "page.route", "page.title", "security", "security.roles", "security.policy"];

    public ClaimReading? Read(ClaimContext context)
    {
        var type = context.Type ?? context.TypeOf(context.Element);
        if (!VueCode.IsVue(type))
        {
            return null;
        }

        var code = context.Code;
        var records = VueCode.Records(code).Where(x => x.Component == type).ToList();
        var file = UiCode.FileOf(code, type!.At.File);
        switch (context.Kind)
        {
            case "component.kind":
            {
                // A Dialog is a component the code shows as one; nothing in its own code says so.
                if (context.Expected == "Dialog")
                {
                    return ClaimReading.CantVerify("noRule", "A Vue component's own code doesn't say whether it is a dialog.", type.At);
                }

                if (records.Count > 0)
                {
                    // A routed component whose child routes render in its own router view is their layout as much as a page.
                    // Its router view may be in a part it renders, or in a component of a package out of scope (an app's layout
                    // wrapping a shared one): a record with child routes says it renders them, as vue-router needs.
                    if (context.Expected == "Layout" && records.FirstOrDefault(x => x.Parent) is { } parent)
                    {
                        return ClaimReading.Compared("Layout", VueCode.HostedRouterView(code, type)?.At ?? parent.At, true);
                    }

                    return ClaimReading.Compared("Page", records[0].At, context.Expected == "Page");
                }

                if (file is not null && UiCode.Markup(file).FirstOrDefault(VueCode.IsRouterView) is { } view)
                {
                    // A part another component renders, holding the router view for it (a layout's content.vue), is a component
                    // of that layout: less precise than a Layout, but true.
                    if (context.Expected == "Component" && VueCode.RenderedBy(code, type) is { } part)
                    {
                        return ClaimReading.Compared("Component", part.At, true);
                    }

                    return ClaimReading.Compared("Layout", view.At, context.Expected == "Layout");
                }

                // A layout whose router view is in a part it renders (<LayoutContent>, whose content.vue holds it) hosts it all the
                // same; one the model calls a Component is less precise, but true.
                if (context.Expected == "Layout" && VueCode.HostedRouterView(code, type) is { } hosted)
                {
                    return ClaimReading.Compared("Layout", hosted.At, true);
                }

                return ClaimReading.Absent(type.At, "Component");
            }
            case "page.route":
                if (records.FirstOrDefault(x => x.Path.Contains(UiCode.Hole)) is { } computed)
                {
                    return ClaimReading.CantVerify("unreadable", "A route's path is computed.", computed.At);
                }

                return records.Count == 0
                    ? ClaimReading.Absent(type.At)
                    : ClaimReading.Stated(string.Join(", ", records.Select(x => UiCode.ModelRoute(x.Path)).Order(StringComparer.Ordinal)), records[0].At);
            case "page.title":
                return Title(code, type, file, records);
            case "security":
                // Vue has no standard way to secure a component: code that guards none states None, by saying nothing.
                return context.Expected == "None"
                    ? ClaimReading.Absent(type.At, "None")
                    : ClaimReading.CantVerify("noRule", "Vue has no standard way to secure a component; a house reader says what secures one.", type.At);
            default:
                return ClaimReading.CantVerify("noRule", "Vue has no standard way to secure a component; a house reader says what secures one.", type.At);
        }
    }

    /// <summary>A title its route record's <c>meta</c> gives, or its code sets with <c>document.title =</c>, <c>useTitle</c> or <c>useHead({ title })</c>.</summary>
    private static ClaimReading Title(CodeGraph code, TypeNode type, FileNode? file, IReadOnlyList<UiCode.RouteRecord> records)
    {
        foreach (var record in records)
        {
            if (record.Value?.Members.FirstOrDefault(x => x.Member == "meta")?.Value.Members.FirstOrDefault(x => x.Member == "title")?.Value is { } meta)
            {
                return Titled(code.StringOf(meta), meta.At);
            }
        }

        foreach (var (_, _, unit) in file is null ? [] : UiCode.Units(code, file))
        {
            if (unit.Assignments.FirstOrDefault(x => x.Target is "document.title") is { } assigned)
            {
                return Titled(code.StringOf(assigned.Value), assigned.Value.At);
            }

            if (unit.Calls.FirstOrDefault(x => x.Name is "useTitle" or "useHead" && x.Arguments.Count > 0) is { } call)
            {
                var value = call.Name == "useHead" ? call.Arguments[0].Members.FirstOrDefault(x => x.Member == "title")?.Value : call.Arguments[0];
                if (value is not null)
                {
                    return Titled(code.StringOf(value), value.At);
                }
            }
        }

        return ClaimReading.Absent(type.At);

        static ClaimReading Titled(LiteralNode literal, Span at) => literal is { Kind: "string", Value: { } text }
            ? ClaimReading.Stated(text, at)
            : ClaimReading.CantVerify("unreadable", "The page's title is computed.", at);
    }
}

/// <summary>
/// A Vue component's props, emits and functions: the code a Property, Event Emitter or operation is, and what a Property is to
/// its page (bindable, a route or query parameter). A store's members are <c>intent.typescript.ui</c>'s.
/// </summary>
internal sealed class Members : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["member.exists", "member.type", "member.nullable", "property.query", "property.route", "property.bindable"];

    public ClaimReading? Read(ClaimContext context)
    {
        var element = context.Element;
        var owner = context.Type ?? (element.ParentElement is { } parent ? context.TypeOf(parent) : null);
        if (!VueCode.IsVue(owner))
        {
            return null;
        }

        var code = context.Code;

        // Vue's props and emits are camel case in the script and kebab case in templates; the model may name them either way.
        var kind = UiCode.Bound(context, "Event") is not null ? "event" : UiCode.Bound(context, "Operation") is not null ? "method" : "property";
        var words = UiCode.Words(element.Name);
        var member = context.Member ?? owner!.Members.Where(x => UiCode.Words(x.Name) == words)
            .OrderByDescending(x => x.Kind == kind).ThenByDescending(x => x.Name == element.Name).FirstOrDefault();
        if (context.Kind is "member.type" or "member.nullable")
        {
            // A declared member's type is the engine's own rule; a Property found where the page reads it from its route is the
            // string the router gives, missing where a route showing the page lacks it, or, for a query value, wherever the URL does.
            if (context.Member is not null || member is not null)
            {
                return null;
            }

            var paths = VueCode.Records(code).Where(x => x.Component == owner).Select(x => x.Path).ToList();
            return context.Kind == "member.type"
                ? Parameter(code, owner!, element.Name) is { } given ? UiCode.RouterGivenType(context, owner!.Name, given) : null
                : Reads(code, owner!, "params", element.Name) is { } parameter ? UiCode.RouterGivenNullable(context, owner!.Name, parameter, false, paths)
                : Reads(code, owner!, "query", element.Name) is { } value ? UiCode.RouterGivenNullable(context, owner!.Name, value, true, paths)
                : null;
        }

        switch (context.Kind)
        {
            case "member.exists":
            {
                if (member is null)
                {
                    // A page's Property can be what its route gives it: useRoute().params.id.
                    var what = kind switch { "event" => "an emit", "method" => "a function", _ => "a prop or state" };
                    return kind == "property" && Parameter(code, owner!, element.Name) is { } read
                        ? ClaimReading.Found(read, read)
                        : ClaimReading.Missing($"`{owner!.At.File}`", $"{what} named `{UiCode.Camel(element.Name)}`");
                }

                // A Property is a prop or the component's own state, an operation a function (or a const holding one), an Event Emitter an emit.
                var fits = kind switch
                {
                    "event" => member.Kind == "event",
                    "method" => member.Kind is "method" or "field",
                    _ => member.Kind is "property" or "field"
                };
                return fits
                    ? ClaimReading.Found(member)
                    : ClaimReading.Compared($"a {member.Kind}", member.At, false, $"`{member.Name}` is a {member.Kind}, not {kind switch { "event" => "an emit (defineEmits)", "method" => "a function", _ => "a prop or state" }}.");
            }
            case "property.bindable":
            {
                // v-model: defineModel, or a prop with an update:prop emit. What the route gives a page isn't bindable.
                if (member is null)
                {
                    return ClaimReading.Absent(owner!.At, "false");
                }

                var model = member.Modifiers.Contains("model")
                            || owner!.Members.Any(x => x.Kind == "event" && (x.Name == $"update:{member.Name}" || x.Name == $"update:{UiCode.Kebab(member.Name)}"));
                return model ? ClaimReading.Compared("true", member.At, context.Expected == "true") : ClaimReading.Absent(member.At, "false");
            }
            default:
            {
                // A route or query parameter: its record's props give it from the route, or the component reads it from the route.
                var from = context.Kind == "property.route" ? "params" : "query";
                var at = member?.At ?? owner!.At;
                var records = VueCode.Records(code).Where(x => x.Component == owner).ToList();
                var camel = Regex.Escape(UiCode.Camel(element.Name));
                var given = from == "params"
                    ? records.Any(x => x.Props is "true" && Regex.IsMatch(x.Path, $@":{camel}\b", RegexOptions.IgnoreCase))
                    : records.Any(x => x.Props is { } props && Regex.IsMatch(props, $@"query\s*\.\s*{camel}\b", RegexOptions.IgnoreCase));
                if (given || Reads(code, owner!, from, element.Name) is not null)
                {
                    return ClaimReading.Compared("true", at, context.Expected == "true");
                }

                return ClaimReading.Absent(at, "false");
            }
        }
    }

    /// <summary>
    /// Where the component reads a route's parameter or query value of the name: <c>route.params.id</c>, <c>$route.query.q</c>,
    /// <c>useRoute().params.id</c>, or through a local holding <c>useRoute()</c>, optional chaining or not (<c>route.params?.id</c>).
    /// Another object's <c>params</c>
    /// (<c>draft.params.inReplyToId</c>) is no route's.
    /// </summary>
    private static Span? Reads(CodeGraph code, TypeNode component, string from, string name)
    {
        var camel = Regex.Escape(UiCode.Camel(name));
        var holders = component.Members.Where(x => x.Value is { } value && Regex.IsMatch(value.Text, @"^\s*useRoute\s*\(")).Select(x => Regex.Escape(x.Name))
            .Append(@"\$?route").Append(@"useRoute\s*\(\s*\)").Append(@"this\s*\.\s*\$route").Append(@"(?:[\w$]+\s*\.\s*)?currentRoute(?:\s*\.\s*value)?");
        // Optional chaining reads the same value: route.params?.id, route?.params.id.
        var pattern = new Regex($@"(?:^|[^\w$.])(?:{string.Join("|", holders)})\s*\??\.\s*{from}\s*(\??\.\s*{camel}\b|(?:\?\.)?\[\s*['""]{camel}['""]\s*\])", RegexOptions.IgnoreCase);
        if (UiCode.FileOf(code, component.At.File) is not { } file)
        {
            return null;
        }

        foreach (var (_, _, unit) in UiCode.Units(code, file))
        {
            if (unit.Calls.SelectMany(x => x.Arguments).Concat(unit.Assignments.Select(x => x.Value)).FirstOrDefault(x => pattern.IsMatch(x.Text)) is { } value)
            {
                return value.At;
            }
        }

        return component.Members.FirstOrDefault(x => x.Value is { } value && pattern.IsMatch(value.Text))?.At
               ?? UiCode.Markup(file).SelectMany(x => x.Attributes).FirstOrDefault(x => x.Value is { } value && pattern.IsMatch(value))?.At;
    }

    private static Span? Parameter(CodeGraph code, TypeNode component, string name) => Reads(code, component, "params", name) ?? Reads(code, component, "query", name);
}

/// <summary>
/// What a Vue component uses, navigates to, opens and calls: a child component's tag in its template (Pascal or kebab case), a
/// <c>&lt;RouterLink to&gt;</c> or <c>:to</c>, a call written in a directive, and what its script does (<see cref="ScriptLinks"/>).
/// </summary>
internal sealed class VueLinks : ScriptLinks
{
    protected override bool Answers(TypeNode type) => VueCode.IsVue(type);

    protected override IReadOnlyList<MarkupNode> Markup(FileNode file, TypeNode type) => UiCode.Markup(file).ToList();

    protected override bool Tagged(MarkupNode tag, string name) => tag.Tag == name || tag.Tag == UiCode.Kebab(name);

    protected override IEnumerable<(string? Path, Span At)> MarkupLinks(CodeGraph code, TypeNode type, IReadOnlyList<MarkupNode> markup)
    {
        foreach (var attribute in markup.SelectMany(x => x.Attributes))
        {
            if (attribute is { Directive: null, Name: "to" or "href" } && attribute.Literal is { Kind: "string", Value: { } to })
            {
                yield return (to, attribute.At);
            }
            else if (attribute is { Directive: "bind", Argument: "to" } && attribute.Value is { } value && (UiCode.Written(value) is not null || Path(value) is not null || RouteName(value) is null))
            {
                yield return (UiCode.Written(value) ?? Path(value), attribute.At);
            }
        }

        // :to="{ path: '/cart' }"
        static string? Path(string value) => Regex.Match(value, @"path\s*:\s*(['""`][^'""`]*['""`])") is { Success: true } path ? UiCode.Written(path.Groups[1].Value) : null;
    }

    /// <summary>The route a <c>:to</c> names: <c>:to="{ name: 'status', params }"</c>.</summary>
    protected override IEnumerable<(string Name, Span At)> MarkupRouteNames(IReadOnlyList<MarkupNode> markup) =>
        markup.SelectMany(x => x.Attributes)
            .Where(x => x is { Directive: "bind", Argument: "to" } && x.Value is { } value && UiCode.Written(value) is null)
            .Select(x => (Name: RouteName(x.Value!), x.At))
            .Where(x => x.Name is not null)
            .Select(x => (x.Name!, x.At));

    private static string? RouteName(string value) =>
        Regex.Match(value, @"^\s*\{.*\bname\s*:\s*(['""`][^'""`$]*['""`])", RegexOptions.Singleline) is { Success: true } name ? UiCode.Written(name.Groups[1].Value) : null;

    /// <summary>The routes vue-router (or Nuxt's pages) gives that name: a record's <c>name</c>, or a page's.</summary>
    protected override IEnumerable<string> NamedRoute(CodeGraph code, string name) =>
        VueCode.Records(code).Where(x => x.Name == name).Select(x => UiCode.ModelRoute(x.Path));

    /// <summary>
    /// The functions a template calls by name, in a directive's value or an interpolation: <c>:to="getStatusRoute(status)"</c>,
    /// <c>@click="openDialog()"</c>, <c>{{ formatDate(at) }}</c>. A method called on something (<c>api.save()</c>) isn't one.
    /// </summary>
    protected override IEnumerable<(string Name, Span At)> MarkupCalled(IReadOnlyList<MarkupNode> markup)
    {
        foreach (var node in markup.SelectMany(x => x.DescendantsAndSelf()))
        {
            var expressions = node.Attributes.Where(x => x.Directive is not null && x.Value is not null).Select(x => (Text: x.Value!, x.At))
                .Concat(node.Values.Select(x => (x.Text, node.At)));
            foreach (var (text, at) in expressions)
            {
                foreach (Match call in Called.Matches(text))
                {
                    yield return (call.Groups[1].Value, at);
                }
            }
        }
    }

    private static readonly Regex Called = new(@"(?<![\w$.])([A-Za-z_$][\w$]*)\s*\(");

    protected override MarkupAttributeNode? MarkupCall(IReadOnlyList<MarkupNode> markup, string name)
    {
        var written = new Regex($@"\.{Regex.Escape(name)}\s*\(");
        return markup.SelectMany(x => x.Attributes).FirstOrDefault(x => x.Directive is not null && x.Value is { } value && written.IsMatch(value));
    }
}
