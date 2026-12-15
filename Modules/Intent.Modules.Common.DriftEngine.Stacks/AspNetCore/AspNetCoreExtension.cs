using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.AspNetCore;

/// <summary>
/// How ASP.NET Core code states the HTTP claims (<see cref="Http.HttpExtension"/>): a controller's route, verb, binding,
/// authorization and API explorer attributes, and a Minimal API router's endpoint mappings (<see cref="MinimalApiReader"/>),
/// an endpoint's OpenAPI operationId and API description exclusion included (<see cref="OpenApi"/>). It adds no
/// claims of its own, so a Spring MVC extension reads the same claims from its annotations.
/// </summary>
public sealed class AspNetCoreExtension : IDriftExtension
{
    public string Id => "intent.aspnetcore";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["csharp"];

    public IEnumerable<ICodeReader> Readers { get; } = [new MinimalApiReader(), new ApiVersioningReader(), new AspNetCoreDetector()];

    // The Minimal API reader comes first (the later one does) and passes on anything that isn't an endpoint.
    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new AspNetCoreClaims(), new MinimalApiClaims()];

    public IEnumerable<IMemberRefiner> Refiners { get; } = [new TypedActionResults()];

    public IEnumerable<IDriftRule> Rules { get; } = [new ConventionalRoutes()];

    public IEnumerable<IOptInRule> OptInRules { get; } = [new UnmodelledEndpoints()];
}

/// <summary>
/// An Operation with no Route of its own is at its service's Route, and a Web API 2 action with no route of its own isn't
/// at its controller's: Web API 2 serves it on a conventional route (<see cref="Binding.ConventionalRoute"/>), as ASP.NET
/// Core does an action whose controller has no route either. An empty Route
/// makes no <c>operation.route</c> claim (it is stated only when set), so this rule reads that case: the diagram puts
/// the endpoint at the service's Route, and the code serves it somewhere else.
/// </summary>
internal sealed class ConventionalRoutes : IDriftRule
{
    private const string Designer = "Services";

    public string Id => "aspnetcore/conventional.route";

    public IEnumerable<Finding> Check(RuleContext context)
    {
        if (context.Code.Get<AspNetCoreCode>() is null || !context.Model.Designers.Contains(Designer))
        {
            yield break;
        }

        foreach (var operation in context.Model.Elements(Designer, "Operation"))
        {
            if (!context.Model.HasStereotype(operation, "Http Settings")
                || !string.IsNullOrWhiteSpace(context.Model.Stereotype(operation, "Http Settings", "Route"))
                || context.Model.Owner(operation) is not { } service
                || context.Model.Stereotype(service, "Http Service Settings", "Route") is not { Length: > 0 } serviceRoute
                || context.TypeOf(Designer, service) is not { } located
                // An application service is served by the controller whose actions delegate to it (ServedServices).
                || (AspNetCoreClaims.IsController(context.Code, located) ? located : ServedServices.ControllerOf(context.Code, located)) is not { } owner
                // Only a controller is served on a conventional route: a Minimal API router maps its own (2026-11-25, a migrated
                // eShop's router read as served on another project's MapDefaultControllerRoute).
                || !AspNetCoreClaims.IsController(context.Code, owner)
                || (owner == located ? context.MemberOf(Designer, operation) : ServedServices.ActionOf(context.Code, owner, located, context.MemberOf(Designer, operation), operation.Name)) is not { } member
                || !context.Scope.Checks(member.At.File)
                || Binding.ConventionalRoute(context.Code, owner, member) is not { } conventional
                || Binding.Normal(conventional[2..]) == Binding.Normal(serviceRoute))
            {
                continue;
            }

            var framework = Binding.WebApi2(context.Code, owner) ? "Web API 2" : "ASP.NET Core";
            yield return new Finding("aspnetcore/conventional.route", Designer, "ModelCode", "error",
                $"`{owner.Name}.{member.Name}` ({member.At.File}:{member.At.Line}) has no route of its own, so {framework} doesn't serve it under its controller's route but on the conventional route `{conventional[2..]}`. The diagram puts Operation `{operation.Name}` at its service's Route, `{serviceRoute}`. Give the action a `[Route]`, or set the Operation's Route to `{conventional}`.",
                new Anchor(File: member.At.File, Line: member.At.Line),
                Against: [new Anchor(Element: operation.Id)])
            {
                Corrections = [new ModelCorrection(ModelCorrection.SetStereotype, operation.Id) { Stereotype = "Http Settings", Properties = new Dictionary<string, string> { ["Route"] = conventional } }]
            };
        }
    }
}

/// <summary>
/// ASP.NET Core is in the code: a controller, an attribute-routed action, or a Minimal API endpoint. ASP.NET Web API 2
/// (<c>System.Web.Http</c>) states the same claims with the same attributes, and its <c>[RoutePrefix]</c>, so it is read
/// alike. A Razor component's <c>[Route]</c> (its <c>@page</c>) is a page's route, not an endpoint's.
/// </summary>
internal sealed class AspNetCoreCode;

internal sealed class AspNetCoreDetector : ICodeReader
{
    // [Authorize] and [AllowAnonymous] are ASP.NET Core's on any endpoint, a gRPC service's methods included.
    private static readonly HashSet<string> Attributes =
        ["ApiController", "Route", "RoutePrefix", "HttpGet", "HttpPost", "HttpPut", "HttpDelete", "HttpPatch", "AcceptVerbs", "Authorize", "AllowAnonymous"];

    public void Read(CodeGraph graph)
    {
        // A router that maps a group, but no endpoint yet, is still ASP.NET Core's: an Operation it no longer maps is missing.
        if (graph.Get<MinimalApiModel>() is { Endpoints.Count: > 0 } or { Routers.Count: > 0 }
            || graph.Types.Any(x => x.Kind != "component" && x.Attributes.Concat(x.Members.SelectMany(m => m.Attributes)).Any(a => Attributes.Contains(a.Name))
                                    || graph.Supertypes(x).Any(s => s is "ControllerBase" or "Controller" or "ApiController" or "ODataController")))
        {
            graph.Set(new AspNetCoreCode());

            // [FromServices] IGetAccountUseCase useCase: the container supplies it, so it is no part of the action's signature.
            foreach (var parameter in graph.Types.SelectMany(x => x.Members).Where(x => x.Kind == "method").SelectMany(x => x.Parameters)
                         .Where(x => x.Attributes.Any(a => a.Name is "FromServices" or "FromKeyedServices")))
            {
                graph.InjectedParameters.Add(parameter);
            }
        }
    }
}

internal sealed class AspNetCoreClaims : IClaimReader
{
    private static readonly HashSet<string> HttpVerbs = ["HttpGet", "HttpPost", "HttpPut", "HttpDelete", "HttpPatch", "HttpHead", "HttpOptions"];

    /// <summary>The name prefixes Web API 2 takes an unattributed action's verb from.</summary>
    private static readonly string[] ConventionVerbs = ["Get", "Post", "Put", "Delete", "Patch", "Head", "Options"];

    private static readonly Dictionary<string, string> BindingSources = new()
    {
        ["FromBody"] = "From Body", ["FromRoute"] = "From Route", ["FromQuery"] = "From Query", ["FromHeader"] = "From Header", ["FromForm"] = "From Form",
        // Injected from the container, not bound from the request: a modelled request Parameter there is wrong.
        ["FromServices"] = "From Services"
    };

    public IReadOnlyCollection<string> Kinds { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "type.exists", "service.route", "operation.verb", "operation.route", "parameter.source", "parameter.name", "operation.status", "endpoint.exists", "security",
        "security.roles", "security.policy", "service.versions", "operation.versions", "api.versionScheme", OpenApi.OperationIdKind, OpenApi.IgnoreKind,
        Http.MediaType.Kind
    };

    /// <summary>The attributes whose <c>Name</c> is the name a parameter is bound by: Web API 2's <c>[FromUri]</c> too.</summary>
    private static readonly HashSet<string> NamedBindings = ["FromHeader", "FromQuery", "FromRoute", "FromForm", "FromUri", "ModelBinder", "BindProperty"];

    public ClaimReading? Read(ClaimContext context)
    {
        // No ASP.NET Core in the code: the claim is another framework's to read, or can't be verified.
        if (context.Code.Get<AspNetCoreCode>() is null)
        {
            return null;
        }

        // A Service whose own type is an application service is served by the controller whose actions delegate to it.
        if (context.Kind != "type.exists" && Served(context) is { } controller)
        {
            if (controller.Reading is { } reading)
            {
                return reading;
            }

            context = controller.Context!;
        }

        // A Command or Query is served by the controller action that dispatches it (DispatchedRequests).
        TypeNode? request = null;
        TypeNode? handlerOwner = null;
        if (context.Kind is not ("type.exists" or "member.exists") && context.Claim.Designer == "Services" && DispatchedRequests.RequestOf(context.Element) is not null)
        {
            var dispatched = Dispatched(context);
            if (dispatched.Reading is { } reading)
            {
                return reading;
            }

            if (dispatched.Context is null)
            {
                return null;
            }

            (context, request, handlerOwner) = (dispatched.Context, dispatched.Request, dispatched.Owner);
        }

        switch (context.Kind)
        {
            case "type.exists":
                return Controller(context);
            case "service.route":
            {
                // Web API 2's [RoutePrefix] is the controller's route, as ASP.NET Core's [Route] on the controller is. ASP.NET
                // Core's [Route] is inherited, so with none of its own a controller is at its nearest base's, [controller] being
                // its own name (BaseController's [Route("api/[controller]")] routes ActivitiesController at api/activities);
                // Web API 2's [RoutePrefix] isn't.
                var type = context.Type!;
                var route = ControllerRoute(context.Code, type);
                // With none, a controller a conventional route serves is under that route's prefix up to its {controller}: the
                // routing's convention, not a value the code states, so unmodelled.value doesn't report it.
                if (route is null && IsController(context.Code, type) && Binding.ConventionalPrefix(context.Code, type) is { } conventional)
                {
                    return ClaimReading.Defaulted(conventional, type.At, "no route attribute: a conventional route serves its actions");
                }

                if (route is null)
                {
                    return ClaimReading.Absent(type.At);
                }

                return Template(context.Code, route, type) is { } template ? Value(Tokens(template, type.Name, null), route.At) : UnreadableRoute(route);
            }
            case "operation.verb":
            {
                var member = context.Member!;
                var owner = context.Code.Types.FirstOrDefault(x => x.Members.Contains(member));
                if (Verbs(context.Code, owner, member) is { } stated)
                {
                    if (stated.Verbs is [var only])
                    {
                        return ClaimReading.Stated(only, stated.At);
                    }

                    // An action with several verb attributes ([HttpGet] and [HttpPost]), or an [AcceptVerbs] listing several, serves
                    // each, so the one Verb the designer takes is true when it is any of them.
                    var served = stated.Verbs.FirstOrDefault(x => string.Equals(x, context.Expected, StringComparison.OrdinalIgnoreCase));
                    return ClaimReading.Compared(served ?? string.Join(", ", stated.Verbs), stated.At, served is not null);
                }

                if (context.Expected is { Length: > 0 } modelled)
                {
                    // An ASP.NET Core action with no verb attribute serves every verb, so it serves the one the model gives. That is the
                    // framework's convention, not a value the code states, so unmodelled.value doesn't report it.
                    return ClaimReading.Defaulted(modelled, member.At, "no verb attribute: it serves every verb");
                }

                return ClaimReading.Absent(member.At);
            }
            case "operation.route":
            {
                // The action's own template, from [Route] or the verb attribute; the controller's route is service.route. A
                // request's action is of the controller that declares it.
                var member = context.Member!;
                var owner = request is null ? context.TypeOf(context.Owner(context.Element)!)! : context.Code.Types.First(x => x.Members.Contains(member));
                var route = Route(context.Code, owner, member);
                if (route.Unread is { } unread)
                {
                    return UnreadableRoute(unread);
                }

                if (request is not null)
                {
                    return RequestRoute(context.Code, owner, route.Route, route.At);
                }

                // Under a controller with no route of its own, a conventional route's absolute form is its relative one too:
                // OData's ~/odata/RequestPacks is odata/RequestPacks, as a migrated application's model states it.
                if (route.Route is ['~', '/', .. var relative] && !new[] { owner }.Concat(context.Code.Bases(owner)).Any(x => x.Attributes.Any(a => a.Name is "Route" or "RoutePrefix" && a.Arguments.Count > 0))
                    && Binding.Normal(context.Expected) == Binding.Normal(relative))
                {
                    return ClaimReading.Compared(relative, route.At, true);
                }

                return Value(route.Route, route.At);
            }
            case "parameter.source":
            {
                // A binding attribute states the source; without one, it is where ASP.NET binds it (Binding). A request's field is
                // bound by its handler's parameter of its name, or by its property of the request the handler takes whole.
                var member = context.Member!;
                if (Bound(context, member, request, handlerOwner) is not { } bound)
                {
                    return ClaimReading.Absent(member.At);
                }

                var parameter = bound.Parameter;
                var binding = bound.Property?.Attributes.FirstOrDefault(x => BindingSources.ContainsKey(x.Name))
                              ?? parameter.Attributes.FirstOrDefault(x => BindingSources.ContainsKey(x.Name));
                return binding is not null ? ClaimReading.Stated(BindingSources[binding.Name], binding.At) : Binding.Infer(context, member, parameter, handlerOwner);
            }
            case "parameter.name":
                return BoundName(context, request, handlerOwner);
            case "operation.status":
                return Http.SuccessStatus.Read(context, context.Member!);
            case "api.versionScheme":
                return Versioning.Scheme(context);
            case "endpoint.exists":
                return Endpoint(context);
            case OpenApi.OperationIdKind or OpenApi.IgnoreKind:
                return OpenApi.Action(context);
            case "service.versions":
            {
                // A controller's [ApiVersion]s, its bases' and its actions' included.
                var type = context.Type!;
                if (!IsController(context.Code, type))
                {
                    return NotAController(type);
                }

                var declared = new[] { type }.Concat(context.Code.Bases(type)).SelectMany(x => x.Attributes).Concat(type.Members.SelectMany(x => x.Attributes));
                return Versioning.Read(context, Versioning.Attributes(declared, "ApiVersion"), type, type.At);
            }
            default:
            {
                // An action's security and versions: its own attributes, then its controller's. An element that is no member of
                // a type, such as a User Interface page's or layout's security, is another stack's to read.
                var member = context.Member ?? context.MemberOf(context.Element);
                if (member is null)
                {
                    return null;
                }

                var owner = context.Code.Types.FirstOrDefault(x => x.Members.Contains(member)) ?? (context.Owner(context.Element) is { } parent ? context.TypeOf(parent) : null);
                if (owner is null)
                {
                    return null;
                }

                if (!IsController(context.Code, owner))
                {
                    // An operation no HTTP setting exposes isn't an HTTP endpoint of this reader's: a gRPC service's rpc, which the
                    // gRPC stack reads, or a service called in process, which states nothing.
                    return Protobuf.GrpcServiceReader.GeneratedBases(context.Code, owner).Any() || !ExposedOverHttp(context) ? null : NotAController(owner);
                }

                if (context.Kind == Http.MediaType.Kind)
                {
                    return Http.MediaType.AspNetCore(context, member, owner);
                }

                if (context.Kind == "operation.versions")
                {
                    var own = Versioning.Attributes(member.Attributes, "MapToApiVersion", "ApiVersion");
                    return Versioning.Read(context, own.Count > 0 ? own : Versioning.Attributes(new[] { owner }.Concat(context.Code.Bases(owner)).SelectMany(x => x.Attributes), "ApiVersion"),
                        owner, member.At);
                }

                // A request's own type's attributes secure it too, as its dispatch pipeline reads them ([Authorize] on the command).
                return Security.Read(context, Security.Attributes(context.Code, member.Attributes, owner).Concat(Security.OfType(context.Code, owner))
                    .Concat(request is null ? Enumerable.Empty<Authorization>() : Security.OfType(context.Code, request))
                    .Concat(AppAuthorization.Of(context.Code).Controllers).ToList(), owner, member.At);
            }
        }
    }

    /// <summary>
    /// A controller: one ASP.NET Core or Web API 2 discovers, by <c>[ApiController]</c> or <c>[Controller]</c>, a controller
    /// base, or a name ending <c>Controller</c>.
    /// </summary>
    internal static bool IsController(CodeGraph code, TypeNode type) =>
        type.Kind == "class"
        && (type.Name.EndsWith("Controller", StringComparison.Ordinal)
            || new[] { type }.Concat(code.Bases(type)).Any(x => x.Attributes.Any(a => a.Name is "ApiController" or "Controller"))
            || code.Supertypes(type).Any(x => x is "ControllerBase" or "Controller" or "ApiController" or "ODataController"));

    /// <summary>
    /// A Service that serves HTTP, whose name no type of the code has, is the controller named for it as Spring MVC's is:
    /// <c>OrdersService</c> is <c>OrdersController</c>; with no such controller, the Minimal API router that maps its Route
    /// as a group (<see cref="MinimalApiClaims.Router"/>). A type of the Service's own name (or its interface's) is left to
    /// the engine's rule, so this only finds what it would have reported missing.
    /// </summary>
    private static ClaimReading? Controller(ClaimContext context)
    {
        var element = context.Element;
        if (element.SpecializationType != "Service" || context.Claim.Designer != "Services"
            || !context.Model.HasStereotype(element, "Http Service Settings") && !element.ChildElements.Any(x => context.Model.HasStereotype(x, "Http Settings"))
            || context.Code.Types.Any(x => x.Name == element.Name || x.Name == $"I{element.Name}"))
        {
            return null;
        }

        var name = (element.Name.EndsWith("Service", StringComparison.Ordinal) ? element.Name[..^"Service".Length] : element.Name) + "Controller";
        return context.Code.Types.Where(x => x.Name == name && IsController(context.Code, x)).ToList() switch
        {
            [var controller] => ClaimReading.Found(controller),
            [] => MinimalApiClaims.Router(context),
            var several => ClaimReading.CantVerify("ambiguous", $"{several.Count} controllers are named `{name}`.", several[0].At, several.Select(x => x.At).ToList())
        };
    }

    /// <summary>
    /// The claim read against the controller that serves its Service (<see cref="ServedServices"/>), when the model serves the
    /// Service over HTTP and its own type is neither a controller nor a Minimal API router; or, for an Operation that
    /// controller has no one action for, its reading: the endpoint is missing, or several actions serve it. Null when the
    /// claim is read where its Service located: a Service the model doesn't serve over HTTP, and an Operation's claim other
    /// than <c>endpoint.exists</c> where the Operation has no Http Settings. A business class a separately modelled controller
    /// calls (an <c>OrdersLogic</c> Service beside an <c>OrdersController</c> Service) is no endpoint, and the gRPC stack's
    /// security claim on its Operations is that stack's to read, not the calling action's.
    /// </summary>
    private static (ClaimContext? Context, ClaimReading? Reading)? Served(ClaimContext context)
    {
        if (context.Claim.Designer != "Services" || ServedServices.ServiceOf(context) is not { } service || !ServedServices.ServesHttp(context.Model, service)
            || context.TypeOf(service) is not { } type
            || IsController(context.Code, type)
            || context.Code.Get<MinimalApiModel>() is { } minimal && (minimal.Routers.Contains(type.Name) || minimal.Endpoints.Any(x => x.Router == type.Name))
            || ServedServices.ControllerOf(context.Code, type) is not { } controller)
        {
            return null;
        }

        var operation = context.Element.SpecializationType switch
        {
            "Operation" => context.Element,
            "Parameter" => context.Element.ParentElement,
            _ => null
        };
        if (operation is not null && context.Kind != "endpoint.exists" && !context.Model.HasStereotype(operation, "Http Settings"))
        {
            return null;
        }

        MemberNode? action = null;
        if (operation is not null)
        {
            var method = context.MemberOf(operation);
            action = ServedServices.ActionOf(context.Code, controller, type, method, operation.Name);
            if (action is null && method is not null && ServedServices.Calling(context.Code, controller, type, method) is { Count: > 1 } several)
            {
                // Overloaded actions (two Web API 2 routes of one action name) each calling the method: the endpoint is there,
                // and which one the Operation is can't be told when none is named for it.
                var names = string.Join(", ", several.Select(x => $"`{x.Name}`"));
                return (null, context.Kind == "endpoint.exists"
                    ? ClaimReading.Compared("present", several[0].At, context.Expected != "absent",
                        $"`{service.Name}.{operation.Name}` is served by {several.Count} actions of `{controller.Name}` ({names}), and the Operation has no Http Settings, so the model says it isn't an endpoint. Give it Http Settings, or stop calling `{type.Name}.{method.Name}` from those actions.")
                    : ClaimReading.CantVerify("ambiguous",
                        $"{several.Count} actions of `{controller.Name}`, the controller that serves `{service.Name}`, call `{type.Name}.{method.Name}` ({names}), and none is named `{operation.Name}`.",
                        several[0].At, several.Select(x => x.At).ToList()));
            }

            if (action is null)
            {
                var what = method is null ? $"is named `{operation.Name}`" : $"calls `{type.Name}.{method.Name}`";
                return (null, context.Kind != "endpoint.exists"
                    ? ClaimReading.CantVerify("unresolved", $"`{controller.Name}`, the controller that serves `{service.Name}`, has no action that {what}.", controller.At)
                    : ClaimReading.Compared("absent", controller.At, context.Expected == "absent",
                        $"`{service.Name}.{operation.Name}` isn't in the code as an endpoint: `{controller.Name}`, the controller whose actions delegate to `{type.Name}`, has no action that {what}. The model states it in the operation's Http Settings. Add the action, or remove its Http Settings."));
            }
        }

        return (context.Seeing(x => x.Id == service.Id ? controller : operation is not null && x.Id == operation.Id ? action : null), null);
    }

    /// <summary>
    /// A Command's or Query's claim, or one on a field of it, read against the controller action that dispatches the request
    /// (<see cref="DispatchedRequests"/>), with the request's own type and the action's controller; or its reading: the endpoint
    /// is the action, or is missing, or several dispatch it. Neither, for one a Minimal API handler dispatches, which
    /// <see cref="MinimalApiClaims"/> reads, except a field's binding, read here from the handler's parameters for both.
    /// </summary>
    private static (ClaimContext? Context, TypeNode? Request, TypeNode? Owner, ClaimReading? Reading) Dispatched(ClaimContext context)
    {
        var element = DispatchedRequests.RequestOf(context.Element)!;
        var what = element.SpecializationType.ToLowerInvariant();
        if (context.TypeOf(element) is not { } request)
        {
            return (null, null, null, ClaimReading.CantVerify("unresolved", $"`{element.Name}`'s own type isn't in the code, so the endpoint that dispatches it can't be found."));
        }

        if (DispatchedRequests.Endpoint(context.Code, request, element) is not { } endpoint)
        {
            var dispatchers = DispatchedRequests.Of(context.Code, request);
            if (dispatchers.Count > 1)
            {
                return (null, request, null, ClaimReading.CantVerify("ambiguous",
                    $"{dispatchers.Count} endpoints dispatch `{request.Name}`, and none is named for it: {string.Join(", ", dispatchers.Select(x => $"`{x.Owner.Name}.{x.Handler.Name}`"))}.",
                    dispatchers[0].Handler.At, dispatchers.Select(x => x.Handler.At).ToList()));
            }

            return (null, request, null, context.Kind == "endpoint.exists"
                ? ClaimReading.Compared("absent", request.At, context.Expected == "absent",
                    $"`{element.Name}` isn't in the code as an endpoint: no controller action or Minimal API handler dispatches `{request.Name}`. The model states it in the {what}'s Http Settings. Add an endpoint that sends it, or remove its Http Settings.")
                : ClaimReading.CantVerify("unresolved", $"No controller action or Minimal API handler dispatches `{request.Name}`, so the code doesn't say how the {what} is served.", request.At));
        }

        if (endpoint.Endpoint is not null && context.Kind is not ("parameter.source" or "parameter.name"))
        {
            return (null, request, endpoint.Owner, null);
        }

        if (context.Kind == "endpoint.exists")
        {
            return (null, request, endpoint.Owner, ClaimReading.Found(endpoint.Handler));
        }

        var id = element.Id;
        return (context.Seeing(x => x.Id == id ? endpoint.Handler : null), request, endpoint.Owner, null);
    }

    /// <summary>The claim's Operation, or its Service, has an HTTP setting: Http Settings, or Http Service Settings.</summary>
    private static bool ExposedOverHttp(ClaimContext context) =>
        context.Model.HasStereotype(context.Element, "Http Settings")
        || context.Element.ParentElement is { } service && context.Model.HasStereotype(service, "Http Service Settings");

    private static ClaimReading NotAController(TypeNode type) =>
        ClaimReading.CantVerify("unresolved", $"`{type.Name}` is neither a controller nor a Minimal API router, so the code doesn't say how it serves its endpoints.", type.At);

    /// <summary>
    /// An Operation's action (<c>endpoint.exists</c>): every public method of a controller is one unless <c>[NonAction]</c>,
    /// as ASP.NET Core and Web API 2 discover them. One without Http Settings states it isn't.
    /// </summary>
    private static ClaimReading? Endpoint(ClaimContext context)
    {
        if (context.Type is not { } type)
        {
            return null;
        }

        if (!IsController(context.Code, type))
        {
            return NotAController(type);
        }

        if (context.MemberOf(context.Element) is not { } member)
        {
            return ClaimReading.CantVerify("unresolved", $"`{type.Name}` has no one method that is `{context.Element.Name}`, so whether it is an action isn't known.", type.At);
        }

        var modelled = context.Expected != "absent";
        var action = member is { Kind: "method", Access: "public", IsStatic: false } && member.Attributes.All(x => x.Name != "NonAction");
        if (!action)
        {
            return ClaimReading.Compared("absent", member.At, !modelled,
                $"`{type.Name}.{member.Name}` isn't in the code as an endpoint: it isn't a public instance method of the controller{(member.Attributes.Any(x => x.Name == "NonAction") ? ", as `[NonAction]` says" : "")}. The model states it in the operation's Http Settings. Make it an action, or remove its Http Settings.");
        }

        if (modelled)
        {
            return ClaimReading.Found(member);
        }

        var reading = ClaimReading.Compared("present", member.At, false,
            $"`{type.Name}.{member.Name}` is an action of the controller, and the Operation has no Http Settings, so the model says it isn't an endpoint. Give it Http Settings, or mark the method `[NonAction]`.");

        // The Http Settings the code states, when it states the verb: an ASP.NET Core action with no verb attribute serves every
        // verb, and which one the diagram should give it is a judgement.
        // An action serving several verbs gets the first: the designer takes one.
        if (Verbs(context.Code, type, member) is not { } verbs)
        {
            return reading;
        }

        return reading.Correcting(new ModelCorrection(ModelCorrection.SetStereotype, context.Element.Id)
        {
            Stereotype = "Http Settings",
            Properties = new Dictionary<string, string> { ["Verb"] = verbs.Verbs[0], ["Route"] = Route(context.Code, type, member).Route ?? "" }
        });
    }

    /// <summary>
    /// The verbs an action states, at the first attribute stating one: every verb attribute's (<c>[HttpGet]</c> and
    /// <c>[HttpPost]</c> on one action serve both), else every verb its <c>[AcceptVerbs]</c> lists, else Web API 2's
    /// convention for an unattributed action, the verb its name starts with (<c>GetOrders</c> is GET), else POST. Null for an
    /// ASP.NET Core action with no verb attribute, which serves every verb.
    /// </summary>
    internal static (IReadOnlyList<string> Verbs, Span At)? Verbs(CodeGraph code, TypeNode? owner, MemberNode member)
    {
        var verbs = member.Attributes.Where(x => HttpVerbs.Contains(x.Name)).ToList();
        var accept = member.Attributes.FirstOrDefault(x => x.Name == "AcceptVerbs" && x.Arguments.Count > 0);
        if (verbs.Count > 0)
        {
            return (verbs.Select(x => x.Name[4..].ToUpperInvariant()).Distinct().ToList(), verbs[0].At);
        }

        if (accept is not null)
        {
            return (accept.Arguments.Select(x => x.ToUpperInvariant()).Distinct().ToList(), accept.At);
        }

        // OData routes an unattributed action by the same convention.
        return owner is not null && (Binding.WebApi2(code, owner) || Binding.OData(code, owner))
            ? ([ConventionVerbs.FirstOrDefault(x => member.Name.StartsWith(x, StringComparison.OrdinalIgnoreCase))?.ToUpperInvariant() ?? "POST"], member.At)
            : null;
    }

    /// <summary>
    /// The route an action states, relative to its controller's: its <c>[Route]</c> or verb attribute's template; with neither,
    /// the conventional route Web API 2 serves it on, or ASP.NET Core one whose controller has no route either; else none.
    /// <c>Unread</c> is the attribute when its template is a value the code doesn't give.
    /// </summary>
    private static (string? Route, Span At, AttributeNode? Unread) Route(CodeGraph code, TypeNode owner, MemberNode member)
    {
        var route = member.Attributes.FirstOrDefault(x => x.Name == "Route" && x.Arguments.Count > 0)
                    ?? member.Attributes.FirstOrDefault(x => HttpVerbs.Contains(x.Name) && x.Arguments.Count > 0);
        if (route is null)
        {
            return (Binding.ConventionalRoute(code, owner, member), member.At, null);
        }

        return Template(code, route, owner) is { } template ? (Tokens(template, owner.Name, member.Name), route.At, null) : (null, route.At, route);
    }

    /// <summary>
    /// A controller's route attribute: its own <c>[Route]</c>, or Web API 2's <c>[RoutePrefix]</c>; with neither, its nearest
    /// base's <c>[Route]</c>, as ASP.NET Core inherits it and Web API 2 doesn't.
    /// </summary>
    private static AttributeNode? ControllerRoute(CodeGraph code, TypeNode type) =>
        type.Attributes.FirstOrDefault(x => x.Name is "Route" or "RoutePrefix" && x.Arguments.Count > 0)
        ?? (IsController(code, type) && !Binding.WebApi2(code, type)
            ? code.Bases(type).Select(b => b.Attributes.FirstOrDefault(x => x.Name == "Route" && x.Arguments.Count > 0)).FirstOrDefault(x => x is not null)
            : null);

    /// <summary>
    /// The whole route a Command's or Query's action serves, as its Http Settings Route gives it with no Service's before it: its
    /// controller's route and its own template (<c>api/products</c> and <c>{id}/activate</c>), or its template alone when that is
    /// absolute (<c>/api/products/{id}/activate</c>, <c>~/...</c>).
    /// </summary>
    private static ClaimReading RequestRoute(CodeGraph code, TypeNode controller, string? action, Span at)
    {
        if (action is not null && (action.StartsWith("~/", StringComparison.Ordinal) || action.StartsWith('/')))
        {
            return ClaimReading.Stated(action.TrimStart('~').TrimStart('/'), at);
        }

        string? prefix = null;
        if (ControllerRoute(code, controller) is { } attribute)
        {
            if (Template(code, attribute, controller) is not { } template)
            {
                return UnreadableRoute(attribute);
            }

            prefix = Tokens(template, controller.Name, null);
        }

        return prefix is null && action is null
            ? ClaimReading.Absent(at)
            : ClaimReading.Stated(string.Join("/", new[] { prefix, action }.Select(x => x?.Trim('/')).Where(x => !string.IsNullOrEmpty(x))), at);
    }

    /// <summary>
    /// The template a route attribute gives, seen from code in <paramref name="from"/>: a literal's, a string constant's it names
    /// (<c>[Route(ApiRoutes.Orders)]</c>), or an interpolated string of them. Null when the code doesn't give it.
    /// </summary>
    private static string? Template(CodeGraph code, AttributeNode route, TypeNode from) =>
        route.Values.FirstOrDefault(x => x.Name is null) is { } value ? code.StringOf(value, from) : null;

    private static ClaimReading UnreadableRoute(AttributeNode route) =>
        ClaimReading.CantVerify("unreadable",
            $"The code can't read `{route.Values.FirstOrDefault(x => x.Name is null)?.Text}`, the template `[{route.Name}]` gives: it isn't a string constant of the in-scope code.", route.At);

    private static ClaimReading Value(string? value, Span at) => value is null ? ClaimReading.Absent(at) : ClaimReading.Stated(value, at);

    /// <summary>
    /// The name a binding attribute gives (<c>[FromHeader(Name = "x-requestid")]</c>), a constant's included. Without one the
    /// code doesn't state it, although ASP.NET would bind by the parameter's own name (decision 4).
    /// </summary>
    private static ClaimReading BoundName(ClaimContext context, TypeNode? request, TypeNode? handlerOwner)
    {
        var member = context.Member!;
        if (Bound(context, member, request, handlerOwner) is not { } bound)
        {
            return ClaimReading.Absent(member.At);
        }

        // A request's property's own binding names it, over the parameter that takes the whole request.
        var parameter = bound.Parameter;
        var attributes = (bound.Property?.Attributes ?? []).Concat(parameter.Attributes).ToList();
        var binding = attributes.FirstOrDefault(x => NamedBindings.Contains(x.Name) && x.Named.ContainsKey("Name"))
                      ?? attributes.FirstOrDefault(x => NamedBindings.Contains(x.Name));
        if (binding?.Values.FirstOrDefault(x => x.Name == "Name") is not { } name)
        {
            return ClaimReading.Absent(binding?.At ?? parameter.At);
        }

        var owner = bound.Property is not null && request is not null ? request : context.Code.Types.FirstOrDefault(x => x.Members.Contains(member)) ?? handlerOwner;
        var value = owner is null ? name.Literal : context.Code.StringOf(name, owner);
        return value is not null
            ? ClaimReading.Stated(value, binding.At)
            : ClaimReading.CantVerify("unreadable", $"The code can't read `{name.Text}`, the name `[{binding.Name}]` gives: it isn't a string constant of the in-scope code.", binding.At);
    }

    /// <summary>
    /// The handler's parameter a modelled Parameter is bound by: the one of its name. A request's field's is found by
    /// <see cref="DispatchedRequests.BindingOf"/>, with the request's property where the handler takes the whole request.
    /// </summary>
    private static (ParameterNode Parameter, MemberNode? Property)? Bound(ClaimContext context, MemberNode member, TypeNode? request, TypeNode? handlerOwner)
    {
        if (request is null)
        {
            return member.Parameters.FirstOrDefault(x => x.Name == context.Element.Name) is { } parameter ? (parameter, null) : null;
        }

        return (context.Code.Types.FirstOrDefault(x => x.Members.Contains(member)) ?? handlerOwner) is { } owner
            ? DispatchedRequests.BindingOf(context.Code, owner, member, request, context.Element.Name)
            : null;
    }

    /// <summary>Route tokens: <c>[controller]</c> is the class name less <c>Controller</c>, <c>[action]</c> the method's.</summary>
    internal static string Tokens(string template, string controller, string? action)
    {
        var name = controller.EndsWith("Controller", StringComparison.Ordinal) ? controller[..^"Controller".Length] : controller;
        var replaced = template.Replace("[controller]", name, StringComparison.OrdinalIgnoreCase);
        return action is null ? replaced : replaced.Replace("[action]", action, StringComparison.OrdinalIgnoreCase);
    }
}
