using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.SpringMvc;

namespace Intent.Modules.Common.DriftEngine.Stacks.Thymeleaf;

/// <summary>
/// Reads the User Interface designer's claims (the <c>intent.ui</c> pack's) from a Spring Boot app's Thymeleaf templates, as
/// <c>intent.jinja</c> reads them from Jinja's: the User Interface package is the templates folder, so a Page, Component or
/// Layout is the template of its folder path and name (<c>partials/cart</c>). A template others decorate (the Layout
/// Dialect's <c>layout:decorate</c>) is a Layout and its <c>layout:fragment</c>s its Regions; one that decorates a layout, or that
/// a Spring MVC handler renders as its page, is a Page, with that handler's GET routes, its request and path parameters as
/// its Properties, and the security Spring Security gives those routes; one other templates include (<c>th:replace</c>,
/// <c>th:insert</c>) is a Component. Its links are its markup's: a page filling a layout's fragment is that Region's Composition,
/// an include is a Composition, a link or GET form to a route that renders a page (following a handler's redirects)
/// navigates to it, and a link, form or htmx request (<c>hx-post</c>) with a handler's verb and route calls its Operation.
/// </summary>
public sealed class ThymeleafExtension : IDriftExtension
{
    public string Id => "intent.thymeleaf";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["java", "thymeleaf"];

    public IEnumerable<ILanguage> Languages { get; } = [new ThymeleafLanguage()];

    public IEnumerable<ICodeReader> Readers { get; } = [new ThymeleafRoutes()];

    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new ThymeleafPages(), new ThymeleafLinks()];
}

/// <summary>A route the Spring MVC code serves (a handler, or a registered view controller), the views it renders and where it redirects.</summary>
internal sealed record ThymeleafRoute(string Verb, string Path, Span At, IReadOnlyList<string> Views, IReadOnlyList<string> Redirects, TypeNode? Controller, MemberNode? Handler);

/// <summary>The templates the run read, by their types and view names, and the Spring MVC routes that render them.</summary>
internal sealed class ThymeleafSite
{
    public const string TemplatesFolder = "src/main/resources/templates/";

    public Dictionary<TypeNode, ThymeleafTemplate> Templates { get; } = [];

    public List<ThymeleafRoute> Routes { get; } = [];

    /// <summary>The members a page's request and path parameters became, with the annotation that binds each.</summary>
    public Dictionary<MemberNode, AttributeNode> Parameters { get; } = [];

    public static ThymeleafSite? Of(CodeGraph graph) => graph.Get<ThymeleafSite>();

    public ThymeleafTemplate? TemplateOf(TypeNode? type) => type is not null && Templates.TryGetValue(type, out var template) ? template : null;

    public ThymeleafTemplate? Template(string view) => Templates.Values.FirstOrDefault(x => x.View == view.Trim('/'));

    public TypeNode? TypeOf(ThymeleafTemplate template) => Templates.FirstOrDefault(x => x.Value == template).Key;

    /// <summary>
    /// The template a Page, Component or Layout stands for, or a Region's Layout's: the one at its folder path and name, else, for
    /// an element in no folder, the one template of its name.
    /// </summary>
    public ThymeleafTemplate? TemplateOf(IElement? element)
    {
        if (element is null)
        {
            return null;
        }

        if (element.SpecializationType == "Region")
        {
            return TemplateOf(element.ParentElement);
        }

        if (element.SpecializationType is not ("Page" or "Component" or "Layout"))
        {
            return null;
        }

        var folders = new List<string>();
        for (var parent = element.ParentElement; parent is { SpecializationType: "Folder" }; parent = parent.ParentElement)
        {
            folders.Insert(0, parent.Name);
        }

        if (Template(string.Join("/", folders.Append(element.Name))) is { } exact)
        {
            return exact;
        }

        return folders.Count == 0 && Templates.Values.Where(x => x.Name == element.Name).ToList() is [var only] ? only : null;
    }

    /// <summary>The view name of a template file (<c>src/main/resources/templates/partials/cart.html</c> is <c>partials/cart</c>).</summary>
    public static string? ViewOf(string path)
    {
        var normalized = path.Replace('\\', '/');
        var at = normalized.StartsWith(TemplatesFolder, StringComparison.Ordinal) ? 0 : normalized.IndexOf("/" + TemplatesFolder, StringComparison.Ordinal) + 1;
        if (at < 0 || (at == 0 && !normalized.StartsWith(TemplatesFolder, StringComparison.Ordinal)) || !normalized.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return normalized[(at + TemplatesFolder.Length)..^".html".Length];
    }

    /// <summary>The GET routes that render a view as their page (not after a redirect).</summary>
    public IReadOnlyList<ThymeleafRoute> PagesOf(ThymeleafTemplate template) => Routes.Where(x => x.Verb == "GET" && x.Views.Contains(template.View)).ToList();

    /// <summary>The views a GET of a path renders, following the redirects a handler returns, as a browser following a link sees them.</summary>
    public IEnumerable<string> ViewsFor(string path, int depth = 0)
    {
        foreach (var route in Routes.Where(x => x.Verb == "GET" && Same(x.Path, path)))
        {
            foreach (var view in route.Views)
            {
                yield return view;
            }

            if (depth < 3)
            {
                foreach (var followed in route.Redirects.SelectMany(x => ViewsFor(x, depth + 1)))
                {
                    yield return followed;
                }
            }
        }
    }

    /// <summary>Two paths are the same route when each segment is equal, or either fills it in (<c>{code}</c>).</summary>
    public static bool Same(string route, string path)
    {
        var left = PathPattern.Segments(route);
        var right = PathPattern.Segments(path);
        return left.Length == right.Length && left.Zip(right).All(x => x.First == x.Second || Variable(x.First) || Variable(x.Second));

        static bool Variable(string segment) => segment.StartsWith('{') && segment.EndsWith('}');
    }

    /// <summary>
    /// Every route the Spring MVC controllers and view controller registrations (<c>registry.addViewController("/").setViewName("home")</c>)
    /// serve, with the views each renders: the view names a handler returns, as a string or a <c>ModelAndView</c>, and where a
    /// <c>redirect:</c> sends it.
    /// </summary>
    public static List<ThymeleafRoute> RoutesOf(CodeGraph graph)
    {
        var routes = new List<ThymeleafRoute>();
        foreach (var controller in SpringMvcDetector.Controllers(graph))
        {
            foreach (var handler in controller.Members.Where(x => x.Kind == "method"))
            {
                var views = new List<string>();
                var redirects = new List<string>();
                foreach (var returned in handler.Body?.Returns ?? [])
                {
                    var value = returned.Creations.FirstOrDefault(x => x.Type.Name == "ModelAndView")?.Arguments.FirstOrDefault() ?? returned;
                    if (graph.StringOf(value) is not { Kind: "string", Value: { } text })
                    {
                        continue;
                    }

                    if (text.StartsWith("redirect:", StringComparison.Ordinal))
                    {
                        redirects.Add(text["redirect:".Length..]);
                    }
                    else if (!text.StartsWith("forward:", StringComparison.Ordinal))
                    {
                        views.Add(text.Trim('/'));
                    }
                }

                routes.AddRange(SpringRoutes.Of(controller, handler).Select(x => new ThymeleafRoute(x.Verb, x.Path, handler.At, views, redirects, controller, handler)));
            }
        }

        foreach (var call in graph.Types.SelectMany(x => x.Members).SelectMany(x => x.Body?.Calls ?? []).Where(x => x.Name == "setViewName" && x.On?.Name == "addViewController"))
        {
            if (call.On!.Arguments.FirstOrDefault() is { } path && graph.StringOf(path) is { Kind: "string", Value: { } route }
                && call.Arguments.FirstOrDefault() is { } argument && graph.StringOf(argument) is { Kind: "string", Value: { } view })
            {
                routes.Add(new ThymeleafRoute("GET", "/" + string.Join("/", PathPattern.Segments(route)), call.At, [view.Trim('/')], [], null, null));
            }
        }

        return routes;
    }
}

/// <summary>
/// Thymeleaf templates of a Spring Boot app: the <c>.html</c> files under <c>src/main/resources/templates/</c>, where Spring
/// Boot's Thymeleaf view resolver reads views from (<c>classpath:/templates/</c>, the default <c>spring.thymeleaf.prefix</c>). A
/// template is named by the code when a Spring MVC handler returns its view name or a view controller sets it, or a template
/// so named decorates or includes it; once the code renders any, the folder holds the rest, such as the <c>error/404</c> pages
/// Spring Boot renders by convention. Each is a component type named for its file, in a namespace of its folder under the
/// templates folder.
/// </summary>
internal sealed class ThymeleafLanguage : IClaimingLanguage
{
    public string Name => "thymeleaf";

    public string Title => "Thymeleaf";

    public bool Reads(string path) => false;

    public bool MayClaim(string path) => ThymeleafSite.ViewOf(path) is not null;

    public bool WrittenIn(string text) =>
        text.Contains("th:", StringComparison.Ordinal) || text.Contains("layout:", StringComparison.Ordinal) || text.Contains("thymeleaf.org", StringComparison.Ordinal);

    public IEnumerable<FileClaim> Claim(string root, IReadOnlyList<string> files, CodeGraph graph)
    {
        var candidates = files.Select(x => (Path: x, View: ThymeleafSite.ViewOf(x))).Where(x => x.View is not null)
            .GroupBy(x => x.View!, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.First().Path, StringComparer.Ordinal);
        if (candidates.Count == 0)
        {
            yield break;
        }

        var pending = new Queue<(string View, string Why)>();
        foreach (var route in ThymeleafSite.RoutesOf(graph))
        {
            foreach (var view in route.Views)
            {
                pending.Enqueue((view, route.Handler is { } handler ? $"`{route.Controller!.Name}.{handler.Name}` returns the view name `{view}`" : $"a view controller sets the view name `{view}`"));
            }
        }

        var named = new Dictionary<string, string>(StringComparer.Ordinal);
        while (pending.TryDequeue(out var next))
        {
            if (named.ContainsKey(next.View) || !candidates.TryGetValue(next.View, out var path))
            {
                continue;
            }

            named[next.View] = next.Why;
            var template = ThymeleafTemplate.Parse(path, next.View, File.ReadAllText(Path.Combine(root, path)));
            foreach (var used in template.Includes.Concat(template.Decorates is { } layout ? [layout] : []))
            {
                pending.Enqueue((used.View, $"`{path}` uses it ({used.Attribute})"));
            }
        }

        if (named.Count == 0)
        {
            yield break;
        }

        foreach (var (view, path) in candidates)
        {
            yield return named.TryGetValue(view, out var why)
                ? new FileClaim(path, ClaimEvidence.Named, $"the Thymeleaf view `{view}`: {why}")
                : new FileClaim(path, ClaimEvidence.Folder, $"in `{ThymeleafSite.TemplatesFolder.TrimEnd('/')}`, which Spring Boot's Thymeleaf view resolver reads the views the code renders from");
        }
    }

    public void Read(string root, IReadOnlyList<string> files, CodeGraph graph, CancellationToken cancellationToken)
    {
        var site = new ThymeleafSite();
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ThymeleafSite.ViewOf(file) is not { } view)
            {
                continue;
            }

            var template = ThymeleafTemplate.Parse(file, view, File.ReadAllText(Path.Combine(root, file)));
            graph.Files.Add(new FileNode { Path = file, Language = Name, Namespaces = [template.Folder] });
            var type = new TypeNode { Name = template.Name, Namespace = template.Folder, Kind = "component", Access = "public", At = template.Decorates?.At ?? new Span(file, 1) };
            type.Files.Add(file);
            graph.Types.Add(type);
            site.Templates[type] = template;
        }

        if (site.Templates.Count > 0)
        {
            graph.Set(site);
        }
    }
}

/// <summary>
/// Once the Java is read: which routes render which templates, and a page's properties, the <c>@RequestParam</c> and
/// <c>@PathVariable</c> parameters of the handlers that render it, by the name the request gives them, nullable when Spring
/// doesn't require them.
/// </summary>
internal sealed class ThymeleafRoutes : ICodeReader
{
    public void Read(CodeGraph graph)
    {
        if (ThymeleafSite.Of(graph) is not { } site)
        {
            return;
        }

        site.Routes.AddRange(ThymeleafSite.RoutesOf(graph));
        foreach (var (type, template) in site.Templates)
        {
            foreach (var parameter in site.PagesOf(template).SelectMany(x => x.Handler?.Parameters ?? []))
            {
                if (parameter.Attributes.FirstOrDefault(x => x.Name is "RequestParam" or "PathVariable") is not { } binding)
                {
                    continue;
                }

                var name = binding.Named.GetValueOrDefault("value") ?? binding.Named.GetValueOrDefault("name") ?? binding.Arguments.FirstOrDefault() ?? parameter.Name;
                name = name.Trim().Trim('"');
                if (type.Members.Any(x => x.Name == name))
                {
                    continue;
                }

                var optional = binding.Name == "RequestParam" && (binding.Named.ContainsKey("defaultValue") || binding.Named.GetValueOrDefault("required")?.Trim() == "false")
                               || Java.JavaReader.MarkedNullable(parameter.Attributes);
                var member = new MemberNode { Name = name, Kind = "property", Access = "public", Type = optional && parameter.Type is { } typed ? Nullable(typed) : parameter.Type, At = parameter.At };
                type.Members.Add(member);
                site.Parameters[member] = binding;
            }
        }
    }

    private static TypeRefNode Nullable(TypeRefNode type) => new()
    {
        Text = type.Text,
        Name = type.Name,
        QualifiedName = type.QualifiedName,
        Arguments = type.Arguments,
        IsArray = type.IsArray,
        IsPredefinedValueType = type.IsPredefinedValueType,
        Language = type.Language,
        NullableMarked = true,
        Nullable = "true"
    };
}

/// <summary>
/// Which template an element is, what kind it is, a page's routes, title and security, a layout's regions, and whether a page's
/// property is a query or route parameter.
/// </summary>
internal sealed class ThymeleafPages : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } =
        ["type.exists", "component.kind", "page.route", "page.title", "region.outlet", "property.route", "property.query", "property.bindable", "security", "security.roles"];

    public ClaimReading? Read(ClaimContext context)
    {
        if (ThymeleafSite.Of(context.Code) is not { } site || context.Claim.Designer != "User Interface")
        {
            return null;
        }

        if (context.Kind.StartsWith("property.", StringComparison.Ordinal))
        {
            return context.Member is { } member && site.Parameters.TryGetValue(member, out var binding)
                ? ClaimReading.Stated(context.Kind switch
                {
                    "property.route" => binding.Name == "PathVariable" ? "true" : "false",
                    "property.query" => binding.Name == "RequestParam" ? "true" : "false",
                    _ => "false"
                }, binding.At)
                : null;
        }

        if (context.Kind == "type.exists")
        {
            return context.Element.SpecializationType is "Page" or "Component" or "Layout" && site.TemplateOf(context.Element) is { } found && site.TypeOf(found) is { } type
                ? ClaimReading.Found(type)
                : null;
        }

        if (context.Kind == "region.outlet")
        {
            if (site.TemplateOf(context.Element.ParentElement) is not { } layout)
            {
                return null;
            }

            return layout.LayoutFragments.FirstOrDefault(x => x.Name == context.Expected) is { } fragment
                ? ClaimReading.Stated(fragment.Name, fragment.At)
                : ClaimReading.Missing(layout.Path, $"a `layout:fragment=\"{context.Expected}\"`");
        }

        if (site.TemplateOf(context.Type) is not { } template)
        {
            return null;
        }

        var at = context.Type!.At;
        var pages = site.PagesOf(template);
        switch (context.Kind)
        {
            case "component.kind":
            {
                if (site.Templates.Values.FirstOrDefault(x => x.Decorates?.View == template.View) is { } decorated)
                {
                    return ClaimReading.Stated("Layout", decorated.Decorates!.At);
                }

                if (template.Decorates is { } decorates)
                {
                    return ClaimReading.Stated("Page", decorates.At);
                }

                if (site.Templates.Values.SelectMany(x => x.Includes).FirstOrDefault(x => x.View == template.View) is { } included)
                {
                    return ClaimReading.Stated("Component", included.At);
                }

                return template.Fragments.FirstOrDefault() is { } fragment ? ClaimReading.Stated("Component", fragment.At)
                    : pages.FirstOrDefault() is { } page ? ClaimReading.Stated("Page", page.At)
                    : ClaimReading.Stated("Page", at);
            }
            case "page.route":
                // A partial a handler also renders on its own (htmx) answers that route as a fragment of the page; only a Page states its routes.
                return pages.Count == 0 || context.Element.SpecializationType != "Page"
                    ? ClaimReading.Absent(at)
                    : ClaimReading.Stated(string.Join(", ", pages.Select(x => x.Path).Distinct()), pages[0].At);
            case "page.title":
                return template.Title is { } title ? ClaimReading.Stated(title.Text, title.At) : ClaimReading.Absent(at);
            default:
                return Security(context, site, template, pages, at);
        }
    }

    /// <summary>
    /// A page's security is what Spring decides for the GET routes that render it: their handlers' annotations, else Spring
    /// Security's central rules. A page anyone may open states <c>None</c> as well as <c>Unsecured</c>, as the User Interface
    /// designer has no Unsecured for a page; a Component's or Layout's, which no route renders, is <c>None</c>.
    /// </summary>
    private static ClaimReading Security(ClaimContext context, ThymeleafSite site, ThymeleafTemplate template, IReadOnlyList<ThymeleafRoute> pages, Span at)
    {
        if (pages.Count == 0 || context.Element.SpecializationType != "Page" || context.Code.Get<SpringMvcCode>() is not { } spring)
        {
            return context.Kind == "security" ? ClaimReading.Absent(at, "None") : ClaimReading.Absent(at);
        }

        var decisions = pages.Select(x => x.Handler is { } handler && x.Controller is { } controller
            ? SpringMvcClaims.Decide(controller, handler, spring)
            : SpringMvcClaims.Central([("GET", x.Path)], template.View, x.At, spring.Security)).ToList();
        var first = decisions[0];
        if (decisions.Any(x => x.Unreadable is null && x.Security != first.Security))
        {
            return ClaimReading.CantVerify("ambiguous", $"The routes that render `{template.Path}` are secured differently.", at, decisions.Select(x => x.At).ToList());
        }

        var decision = first with { Roles = decisions.SelectMany(x => x.Roles).Distinct().ToList() };
        return context.Kind == "security" && decision is { Unreadable: null, Security: "Unsecured" }
            ? ClaimReading.Compared("Unsecured", decision.At, context.Expected is "None" or "Unsecured")
            : SpringMvcClaims.Reading(context.Kind, decision);
    }
}

/// <summary>
/// A template's links. A Composition from a Layout's Region is a Page that decorates the Layout and fills that
/// <c>layout:fragment</c>; from a Page, Component or Layout, a <c>th:replace</c>, <c>th:insert</c> or <c>th:include</c> of the
/// target's template. A Navigation is a link or GET form to a route that renders the target Page, following redirects. A
/// Call Service Operation Action is a link, form or htmx request with the verb and route of the Operation's handler.
/// </summary>
internal sealed class ThymeleafLinks : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["intent.uses", "intent.navigates", "intent.invokes", "intent.target"];

    public ClaimReading? Read(ClaimContext context)
    {
        if (ThymeleafSite.Of(context.Code) is not { } site || context.Element is not IAssociationEnd end
            || context.Owner(end) is not { } source || end.TypeReference.Target() is not IElement target)
        {
            return null;
        }

        // A template the model names that isn't there is its type.exists finding; its links wait on it.
        var missing = new[] { source, target }.FirstOrDefault(x => Template(x) && site.TemplateOf(x) is null);
        if (site.TemplateOf(source) is not { } from)
        {
            return missing is not null && Template(source) ? Blocked(missing) : null;
        }

        if (missing is not null && end.Association?.SpecializationType is "Composition" or "Navigation")
        {
            return Blocked(missing);
        }

        return end.Association?.SpecializationType switch
        {
            "Composition" => Composition(context, site, source, from, target),
            "Navigation" when context.Kind == "intent.navigates" => Navigates(site, from, target),
            "Call Service Operation Action" => Calls(context, from, target),
            _ => null
        };
    }

    /// <summary>A Page, Component or Layout, or a Region of one: an element that stands for a template.</summary>
    private static bool Template(IElement element) =>
        element.SpecializationType is "Page" or "Component" or "Layout"
        || element is { SpecializationType: "Region", ParentElement.SpecializationType: "Page" or "Component" or "Layout" };

    private static ClaimReading Blocked(IElement element)
    {
        var owner = element.SpecializationType == "Region" ? element.ParentElement! : element;
        return ClaimReading.CantVerify("blocked", $"`{owner.Name}`'s template isn't in the code.");
    }

    private static ClaimReading? Composition(ClaimContext context, ThymeleafSite site, IElement source, ThymeleafTemplate from, IElement target)
    {
        if (site.TemplateOf(target) is not { } to || site.TypeOf(to) is not { } type)
        {
            return null;
        }

        Span? found;
        string searched;
        if (source.SpecializationType == "Region")
        {
            found = to.Decorates?.View == from.View && to.LayoutFragments.Any(x => x.Name == source.Name) ? to.Decorates!.At : null;
            searched = $"`{to.Path}` doesn't decorate `~{{{from.View}}}` (`layout:decorate`) and fill its `layout:fragment=\"{source.Name}\"`";
        }
        else
        {
            found = from.Includes.FirstOrDefault(x => x.View == to.View)?.At;
            searched = $"`{from.Path}` has no `th:replace` or `th:insert` of `~{{{to.View}}}`";
        }

        if (context.Kind == "intent.target")
        {
            return found is null ? null : ClaimReading.Stated(type.Name, found);
        }

        return found is not null
            ? ClaimReading.Compared("present", found, true)
            : ClaimReading.Compared("absent", site.TypeOf(from)!.At, false, $"{searched}. Use it there, or remove the Composition.");
    }

    private static ClaimReading? Navigates(ThymeleafSite site, ThymeleafTemplate from, IElement target)
    {
        if (site.TemplateOf(target) is not { } to)
        {
            return null;
        }

        var link = from.Links.Where(x => x.Verb == "GET").FirstOrDefault(x => site.ViewsFor(x.Url).Contains(to.View));
        return link is not null
            ? ClaimReading.Compared("present", link.At, true)
            : ClaimReading.Compared("absent", site.TypeOf(from)!.At, false,
                $"`{from.Path}` has no link or GET form to a route that renders `{to.View}`. Link to it, or remove the Navigation.");
    }

    private static ClaimReading? Calls(ClaimContext context, ThymeleafTemplate from, IElement operation)
    {
        var handler = context.MemberOf(operation) ?? context.LocatedOf(operation, "endpoint.exists", "Services") as MemberNode
            ?? context.LocatedOf(operation, "member.exists", "Services") as MemberNode;
        if (handler is null || context.Code.Types.FirstOrDefault(x => x.Members.Contains(handler)) is not { } controller
            || SpringRoutes.Of(controller, handler).ToList() is not { Count: > 0 } routes)
        {
            return null;
        }

        var link = from.Links.FirstOrDefault(x => routes.Any(r => string.Equals(r.Verb, x.Verb, StringComparison.OrdinalIgnoreCase) && ThymeleafSite.Same(r.Path, x.Url)));
        if (context.Kind == "intent.target")
        {
            return link is null ? null : ClaimReading.Stated(controller.Name, link.At);
        }

        return link is not null
            ? ClaimReading.Compared("present", link.At, true)
            : ClaimReading.Compared("absent", new Span(from.Path, 1), false,
                $"`{from.Path}` has no link, form or htmx request to {string.Join(" or ", routes.Select(x => $"{x.Verb} {x.Path}"))} (`{controller.Name}.{handler.Name}`). Call it there, or remove the link.");
    }
}
