using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Nuxt;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

namespace Intent.Modules.Common.DriftEngine.Stacks.Nitro;

/// <summary>
/// How Nitro's file routes state the HTTP claims (<see cref="Http.HttpExtension"/>), as <c>intent.fastapi</c> reads FastAPI's:
/// a file under a Nuxt app's <c>server/api</c> or <c>server/routes</c> folder (a Nitro app's <c>api</c> or <c>routes</c>) whose
/// default export is an event handler (<c>defineEventHandler</c>, <c>eventHandler</c>, <c>defineCachedEventHandler</c>) is a
/// route: its module a Service's code, its handler (the module's method <c>default</c>) the Operation's. Its route is its path
/// (<c>[id]</c> a parameter, <c>[...slug]</c> a catch-all, <c>index</c> its folder, <c>routes/</c> adding nothing), its verb the
/// file's method suffix (<c>login.post.ts</c>), or any verb when there is none. Its parameters are what the handler reads from
/// the request with h3's helpers, and its route's parameters. It answers only for Nitro's routes.
/// </summary>
public sealed class NitroExtension : IDriftExtension
{
    public string Id => "intent.nitro";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["typescript"];

    public IEnumerable<IMemberRefiner> Refiners { get; } = [new NitroParameters()];

    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new NitroClaims()];
}

/// <summary>A value a route's handler reads from the request: its name, where from (the Parameter Settings Source), its type and where it is read.</summary>
internal sealed record NitroValue(string Name, string Source, TypeRefNode Type, Span At);

/// <summary>A Nitro file route: its file, its handler, its route (the model's syntax), its verb (null for any), what it reads and where it is.</summary>
internal sealed record NitroRoute(string File, MemberNode Handler, string Route, string? Verb, IReadOnlyList<NitroValue> Values, Span At, bool Guarded);

internal static class NitroRoutes
{
    private static readonly string[] Verbs = ["get", "post", "put", "patch", "delete", "head", "options"];
    private static readonly string[] Handlers = ["defineEventHandler", "eventHandler", "defineCachedEventHandler", "cachedEventHandler", "defineLazyEventHandler"];
    private static readonly string[] Scripts = [".ts", ".js", ".mjs", ".mts"];

    private sealed class Cache
    {
        public Dictionary<MemberNode, NitroRoute?> ByHandler { get; } = [];
    }

    /// <summary>The route a handler is, or null for a member that is no Nitro route's handler.</summary>
    public static NitroRoute? Of(CodeGraph code, MemberNode? handler)
    {
        if (handler is not { Name: "default", Kind: "method" } || NuxtProjects.Of(code)?.For(handler.At.File) is not { } app)
        {
            return null;
        }

        if (code.Get<Cache>() is not { } cache)
        {
            code.Set(cache = new Cache());
        }

        if (!cache.ByHandler.TryGetValue(handler, out var route))
        {
            cache.ByHandler[handler] = route = Read(code, app, handler);
        }

        return route;
    }

    /// <summary>The route of a Service's located module: its handler's.</summary>
    public static NitroRoute? OfModule(CodeGraph code, TypeNode? module) =>
        module is { Kind: "module" } ? Of(code, module.Members.FirstOrDefault(x => x is { Name: "default", Kind: "method" })) : null;

    private static NitroRoute? Read(CodeGraph code, NuxtProject app, MemberNode handler)
    {
        var file = handler.At.File;
        var server = app.Server.Length == 0 ? "" : app.Server + "/";
        if (!file.StartsWith(server, StringComparison.Ordinal) || Scripts.FirstOrDefault(x => file.EndsWith(x, StringComparison.OrdinalIgnoreCase)) is not { } script)
        {
            return null;
        }

        var relative = file[server.Length..^script.Length];
        if (!relative.StartsWith("api/", StringComparison.Ordinal) && !relative.StartsWith("routes/", StringComparison.Ordinal))
        {
            return null;
        }

        var tree = TypeScriptSyntax.Of(code)?.Trees.GetValueOrDefault(file);
        var export = tree?.Root.List("statements").FirstOrDefault(x => x.Is("ExportAssignment"));
        var call = Unwrap(export?["expression"]);
        if (export is null || call is null || !call.Is("CallExpression") || !Handlers.Contains(Callee(call)) || Unwrap(call.List("arguments").FirstOrDefault()) is not { } function)
        {
            return null;
        }

        var segments = (relative.StartsWith("routes/", StringComparison.Ordinal) ? relative["routes/".Length..] : relative).Split('/').ToList();
        string? verb = null;
        var last = segments[^1];
        // login.post.ts is POST login; an index file with only a method suffix (.post.ts) is POST its folder, as index.post.ts is.
        if (last.LastIndexOf('.') is var dot and >= 0 && Verbs.Contains(last[(dot + 1)..]))
        {
            verb = last[(dot + 1)..].ToUpperInvariant();
            segments[^1] = last[..dot];
        }

        var parts = segments.Where(x => x is not ("index" or "") && !(x.StartsWith('(') && x.EndsWith(')'))).Select(Segment).ToList();
        var route = string.Join("/", parts);
        var values = Values(function).ToList();

        // A route's parameters are the operation's whether or not the handler reads them.
        foreach (var parameter in parts.Where(x => x.StartsWith('{')).Select(x => x.Trim('{', '}', '*')))
        {
            if (values.All(x => x.Name != parameter))
            {
                values.Add(new NitroValue(parameter, "From Route", Type("string"), export.Span));
            }
        }

        var guarded = code.Files.Any(x => x.Path.StartsWith(server + "middleware/", StringComparison.Ordinal));
        return new NitroRoute(file, handler, route, verb, values, export.Span, guarded);
    }

    /// <summary>
    /// <c>[id]</c> is <c>{id}</c>, <c>[...slug]</c> <c>{*slug}</c>, any other segment as written. An unnamed catch-all
    /// (<c>[...]</c>) is h3's <c>**</c>, whose parameter h3 names <c>_</c> (<c>getRouterParam(event, '_')</c>).
    /// </summary>
    private static string Segment(string segment) =>
        segment == "[...]" ? "{*_}"
        : segment.StartsWith("[...", StringComparison.Ordinal) && segment.EndsWith(']') ? "{*" + segment[4..^1] + "}"
        : segment.StartsWith('[') && segment.EndsWith(']') ? "{" + segment[1..^1] + "}"
        : segment;

    /// <summary>
    /// What the handler reads from the request, in the order it reads it: <c>getRouterParam(event, 'id')</c> and what it
    /// destructures from <c>getRouterParams(event)</c>, from the route; what it destructures from <c>getQuery</c> or
    /// <c>getValidatedQuery</c>, from the query; <c>getHeader(event, 'x')</c>, from a header; and the body <c>readBody</c> or
    /// <c>readValidatedBody</c> gives, one value of the type it is given (<c>readBody&lt;LoginBody&gt;(event)</c>), else an object,
    /// named as the variable holding it, else <c>body</c>.
    /// </summary>
    private static IEnumerable<NitroValue> Values(TypeScriptNode handler)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var call in handler.Descendants().Where(x => x.Is("CallExpression")))
        {
            var name = Callee(call);
            var arguments = call.List("arguments");
            var source = name switch
            {
                "getRouterParam" or "getRouterParams" or "getValidatedRouterParams" => "From Route",
                "getQuery" or "getValidatedQuery" => "From Query",
                "getHeader" or "getRequestHeader" => "From Header",
                "readBody" or "readValidatedBody" or "readRawBody" or "readFormData" or "readMultipartFormData" => name is "readFormData" or "readMultipartFormData" ? "From Form" : "From Body",
                _ => null
            };
            if (source is null)
            {
                continue;
            }

            if (name is "getRouterParam" or "getHeader" or "getRequestHeader" && StringOf(arguments.ElementAtOrDefault(1)) is { } named)
            {
                if (seen.Add(named))
                {
                    yield return new NitroValue(named, source, Type("string"), call.Span);
                }

                continue;
            }

            var holder = call.Ancestors().FirstOrDefault(x => x.Is("VariableDeclaration") && ReferenceEquals(Unwrap(x["initializer"]), call));
            if (source is "From Body" or "From Form")
            {
                var body = holder?["name"] is { Kind: "Identifier" } variable ? variable.Value! : "body";
                var type = call.List("typeArguments").FirstOrDefault() is { } given ? TypeScriptSyntax.TypeOf(given) : Type("object");
                if (seen.Add(body))
                {
                    yield return new NitroValue(body, source, type, call.Span);
                }

                continue;
            }

            if (holder?["name"] is not { Kind: "ObjectBindingPattern" } pattern)
            {
                continue;
            }

            foreach (var element in pattern.List("elements"))
            {
                // { server } reads server; { server: s } reads server into s: what the request carries is server.
                if ((element["propertyName"] ?? element["name"]) is { Kind: "Identifier" } read && seen.Add(read.Value!))
                {
                    yield return new NitroValue(read.Value!, source, Type("string"), element.Span);
                }
            }
        }
    }

    private static TypeRefNode Type(string name) => new() { Text = name, Name = name, QualifiedName = name, Language = TypeScriptLanguage.LanguageName };

    private static string? Callee(TypeScriptNode call) => Unwrap(call["expression"]) switch
    {
        { Kind: "Identifier" } identifier => identifier.Value,
        { Kind: "PropertyAccessExpression" } access => access["name"]?.Value,
        _ => null
    };

    private static TypeScriptNode? Unwrap(TypeScriptNode? node)
    {
        while (node?.Kind is "AwaitExpression" or "ParenthesizedExpression" or "AsExpression" or "NonNullExpression" or "SatisfiesExpression" or "TypeAssertionExpression")
        {
            node = node["expression"];
        }

        return node;
    }

    private static string? StringOf(TypeScriptNode? node) => node?.Kind is "StringLiteral" or "NoSubstitutionTemplateLiteral" ? node.Value : null;
}

/// <summary>
/// A route's handler takes the h3 event; the operation's parameters are what the handler reads from the request
/// (<see cref="NitroRoutes"/>), as FastAPI's injected parameters aren't the operation's.
/// </summary>
internal sealed class NitroParameters : IMemberRefiner
{
    public IReadOnlyCollection<string> Kinds { get; } = ["operation.parameters", "parameter.type", "parameter.nullable", "parameter.default"];

    public MemberNode? Refine(ClaimContext context) =>
        NitroRoutes.Of(context.Code, context.Member) is { } route
            ? context.Member! with { Parameters = route.Values.Select(x => new ParameterNode { Name = x.Name, Type = x.Type, At = x.At }).ToList() }
            : null;
}

/// <summary>
/// What a Nitro route states over HTTP: that it is one, its verb (any, with no method suffix), its route, its service's route
/// (any folder of its path the model cuts it at), where each parameter comes from, its status (<c>setResponseStatus</c>, else
/// 200), and its security: Nitro has no standard way to secure a route, so a route no server middleware runs before is
/// <c>None</c> from silence, and any other security is <c>noRule</c>, for a house reader to say.
/// </summary>
internal sealed class NitroClaims : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } =
        ["endpoint.exists", "operation.verb", "operation.route", "service.route", "parameter.source", "operation.status", Http.MediaType.Kind, "security", "security.roles", "security.policy"];

    public ClaimReading? Read(ClaimContext context)
    {
        if (context.Kind == "service.route")
        {
            return NitroRoutes.OfModule(context.Code, context.Type) is { } served ? ServiceRoute(context, served) : null;
        }

        if (context.Kind == "parameter.source")
        {
            var operation = context.Owner(context.Element);
            var handler = context.Member is { Name: "default" } member ? member : operation is null ? null : context.MemberOf(operation);
            if (NitroRoutes.Of(context.Code, handler) is not { } routed)
            {
                return null;
            }

            return routed.Values.FirstOrDefault(x => x.Name == context.Element.Name) is { } value
                ? ClaimReading.Stated(value.Source, value.At)
                : ClaimReading.Missing(routed.File, $"a value named `{context.Element.Name}` read with getRouterParam(s), getQuery, getHeader or readBody");
        }

        // An endpoint's claim waits on its operation's member: the route is its service's module's.
        var route = NitroRoutes.Of(context.Code, context.Member)
                    ?? (context.Element.Name == "default" && context.Owner(context.Element) is { } routeService ? NitroRoutes.OfModule(context.Code, context.TypeOf(routeService)) : null);
        if (route is null)
        {
            return null;
        }

        switch (context.Kind)
        {
            case "endpoint.exists":
                return context.Expected != "absent"
                    ? ClaimReading.Compared("present", route.At, true)
                    : ClaimReading.Compared("present", route.At, false,
                        $"`{route.File}` is a Nitro route (`{route.Verb ?? "any verb"} {route.Route}`), and the Operation has no Http Settings, so the model says it isn't one. Give it Http Settings, or move the file out of the server's routes.");
            case "operation.verb":
                // A route file with no method suffix answers every verb, the model's among them.
                return route.Verb is null ? ClaimReading.Compared("any", route.At, true) : ClaimReading.Stated(route.Verb, route.At);
            case "operation.route":
            {
                var service = context.Owner(context.Element) is { } owner ? context.Model.Stereotype(owner, "Http Service Settings", "Route") : null;
                var absolute = context.Expected.StartsWith('/') || context.Expected.StartsWith("~/", StringComparison.Ordinal);
                var expected = absolute ? context.Expected.TrimStart('~').Trim('/') : string.Join("/", new[] { service, context.Expected }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim('/')));
                var same = Shape(route.Route) == Shape(expected);
                return ClaimReading.Compared(route.Route, route.At, same,
                    same ? null : $"`{route.File}` answers `{route.Verb ?? "any verb"} /{route.Route}`, its path under the server's routes, not `/{expected}`. The model states it in the operation's Http Settings Route, under its service's Http Service Settings Route.");
            }
            case "operation.status":
                return Status(context, route) is { } status ? ClaimReading.Stated(status.Value, status.At) : ClaimReading.Defaulted("200", route.At, "setResponseStatus");
            case Http.MediaType.Kind:
                return MediaType(context, route);
            case "security":
                return context.Expected == "None" && !route.Guarded
                    ? ClaimReading.Absent(route.At, "None")
                    : ClaimReading.CantVerify("noRule", route.Guarded
                        ? "Nitro has no standard way to secure a route, and server middleware runs before this one: whether it secures it is the app's own convention, which a house reader says."
                        : "Nitro has no standard way to secure a route; a house reader says what secures one.", route.At);
            default:
                return ClaimReading.CantVerify("noRule", "Nitro has no standard way to secure a route; a house reader says what secures one.", route.At);
        }
    }

    /// <summary>The service's route is one of the folders of its routes' path the model may cut it at: <c>api</c>, <c>api/{server}</c>.</summary>
    private static ClaimReading ServiceRoute(ClaimContext context, NitroRoute route)
    {
        var segments = route.Route.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var cuts = Enumerable.Range(0, segments.Length).Select(x => string.Join("/", segments.Take(x))).ToList();
        var expected = context.Expected.Trim().Trim('/');
        var same = cuts.Any(x => Shape(x) == Shape(expected));
        return ClaimReading.Compared(expected, route.At, same,
            same ? null : $"The service's route `{expected}` isn't a folder of `{route.File}`'s route `/{route.Route}`. The model states it in the service's Http Service Settings Route.");
    }

    /// <summary>
    /// The success status the handler sets: <c>setResponseStatus(event, 201)</c>. A 4xx or 5xx it sets is an error path's
    /// (<c>setResponseStatus(event, 400); return useResponseError(...)</c>), never the success status.
    /// </summary>
    private static (string Value, Span At)? Status(ClaimContext context, NitroRoute route) =>
        route.Handler.Calls.FirstOrDefault(x => x.Name == "setResponseStatus" && x.Arguments.Count > 1 && x.Arguments[1].Literal is { Kind: "number" } status
                                                && int.TryParse(status.Value, out var code) && code < 400)
            is { } call ? (call.Arguments[1].Literal!.Value!, call.At) : null;

    /// <summary>
    /// The media type the handler sends: the Content-Type it sets (<c>setHeader(event, 'Content-Type', 'application/json')</c>,
    /// <c>setResponseHeader</c>), else h3's: a returned object as JSON.
    /// </summary>
    private static ClaimReading MediaType(ClaimContext context, NitroRoute route)
    {
        foreach (var call in route.Handler.Calls.Where(x => x.Name is "setHeader" or "setResponseHeader" && x.Arguments.Count > 2))
        {
            if (!string.Equals(context.Code.StringOf(call.Arguments[1]).Value, "Content-Type", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return context.Code.StringOf(call.Arguments[2]).Value is { } value
                ? ClaimReading.Stated(value, call.At)
                : ClaimReading.CantVerify("unresolved", "the Content-Type the handler sets isn't a value the engine reads", call.At);
        }

        return ClaimReading.Defaulted("application/json", route.At, "no Content-Type set: h3 sends a returned object as JSON");
    }

    /// <summary>Routes compare without their parameters' names, case aside: <c>{id}</c> is <c>{server}</c>.</summary>
    private static string Shape(string route) =>
        string.Join("/", route.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).Select(x => x.StartsWith('{') ? (x.StartsWith("{*", StringComparison.Ordinal) ? "{*}" : "{}") : x.ToLowerInvariant()));
}
