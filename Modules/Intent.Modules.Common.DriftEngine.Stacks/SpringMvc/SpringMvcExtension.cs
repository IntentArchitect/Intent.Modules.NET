using System.Text.RegularExpressions;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Java;

namespace Intent.Modules.Common.DriftEngine.Stacks.SpringMvc;

/// <summary>
/// How Spring MVC code states the HTTP claims (<see cref="Http.HttpExtension"/>): a controller's mapping, binding and
/// security annotations. A Service with HTTP settings is its controller, <c>{Name|trimEnd:Service}Controller</c>, so its
/// Operations are the controller's handler methods; and a handler's <c>ResponseEntity&lt;T&gt;</c> returns <c>T</c>.
/// </summary>
public sealed class SpringMvcExtension : IDriftExtension
{
    public string Id => "intent.springmvc";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["java"];

    public IEnumerable<ICodeReader> Readers { get; } = [new SpringMvcDetector()];

    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new SpringMvcClaims()];

    /// <summary>Spring Boot's application and bootstrap settings, in properties and YAML.</summary>
    public IEnumerable<string> ToolFiles =>
    [
        "**/application.properties", "**/application-*.properties", "**/application.yml", "**/application-*.yml",
        "**/application.yaml", "**/application-*.yaml", "**/bootstrap.properties", "**/bootstrap.yml", "**/bootstrap.yaml"
    ];
}

/// <summary>Spring MVC is in the code: its controllers, the classes annotated <c>@RestController</c> or <c>@Controller</c>.</summary>
internal sealed class SpringMvcCode(IReadOnlyList<TypeNode> controllers, CodeGraph graph)
{
    private SpringSecurityRules? _security;

    public IReadOnlyList<TypeNode> Controllers { get; } = controllers;

    /// <summary>Spring Security's central URL rules, read the first time a security claim asks.</summary>
    public SpringSecurityRules Security => _security ??= SpringSecurityRules.Read(graph);
}

internal sealed class SpringMvcDetector : ICodeReader
{
    public void Read(CodeGraph graph)
    {
        var controllers = Controllers(graph);
        if (controllers.Count > 0)
        {
            graph.Set(new SpringMvcCode(controllers, graph));
        }
    }

    /// <summary>
    /// The Spring MVC controllers of the code read so far: a controller annotation in a file that imports Spring, as another
    /// library's <c>@Controller</c> isn't Spring's. A claiming language asks before the code readers run.
    /// </summary>
    public static List<TypeNode> Controllers(CodeGraph graph)
    {
        if (graph.Get<SpringMvcCode>() is { } known)
        {
            return [.. known.Controllers];
        }

        var files = graph.Files.Where(x => x.Imports.Any(i => i.Target.StartsWith("org.springframework.", StringComparison.Ordinal))).Select(x => x.Path).ToHashSet(StringComparer.Ordinal);
        return graph.Types.Where(x => x.Attributes.Any(a => a.Name is "RestController" or "Controller") && x.Files.Any(files.Contains)).ToList();
    }
}

internal sealed class SpringMvcClaims : IClaimReader
{
    private static readonly IReadOnlyDictionary<string, string> Verbs = SpringRoutes.Verbs;

    private static readonly Dictionary<string, string> BindingSources = new()
    {
        ["PathVariable"] = "From Route", ["RequestParam"] = "From Query", ["RequestBody"] = "From Body", ["RequestHeader"] = "From Header"
    };

    /// <summary>What Spring injects into a handler, rather than binding from the request.</summary>
    private static readonly HashSet<string> Injected =
        ["HttpServletRequest", "HttpServletResponse", "HttpSession", "Principal", "Authentication", "BindingResult", "Errors", "Model", "Locale", "WebRequest"];

    /// <summary>
    /// Annotations on a handler's parameter that don't change how Spring resolves it: validation (<c>@Valid</c>,
    /// <c>@Validated</c>, a constraint) and nullability. A parameter with only these binds as an unannotated one does.
    /// </summary>
    private static readonly HashSet<string> Markers =
    [
        "Valid", "Validated", "Nullable", "NonNull", "Nonnull", "NotNull", "NotBlank", "NotEmpty", "Size", "Min", "Max", "Pattern", "Email",
        "Positive", "PositiveOrZero", "Negative", "NegativeOrZero", "DecimalMin", "DecimalMax", "Past", "PastOrPresent", "Future", "FutureOrPresent"
    ];

    /// <summary><c>hasRole('Admin')</c> or <c>hasAnyRole('Admin', 'Support')</c>.</summary>
    private static readonly Regex HasRole = new(@"^has(?:Any)?Role\s*\((?<roles>[^)]*)\)$", RegexOptions.CultureInvariant);

    private static readonly Regex Quoted = new(@"['""](?<value>[^'""]*)['""]", RegexOptions.CultureInvariant);

    public IReadOnlyCollection<string> Kinds { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "type.exists", "operation.returns", "operation.parameters", "service.route", "operation.verb", "operation.route", "parameter.source", "parameter.name",
        "operation.status", "endpoint.exists", "security", "security.roles", "security.policy", "parameter.type", "parameter.nullable", "parameter.default"
    };

    /// <summary>The HTTP claims a Command or Query states in its Http Settings, read from the handler that dispatches it.</summary>
    private static readonly HashSet<string> RequestKinds =
        ["endpoint.exists", "operation.verb", "operation.route", "operation.status", "security", "security.roles", "security.policy", "parameter.source", "parameter.name"];

    public ClaimReading? Read(ClaimContext context)
    {
        // No Spring MVC in the code: the claim is another framework's to read, or can't be verified.
        if (context.Code.Get<SpringMvcCode>() is not { } spring)
        {
            return null;
        }

        // A Command or Query is served by the controller handler that dispatches it, as over ASP.NET Core.
        if (RequestKinds.Contains(context.Kind) && context.Claim.Designer == "Services" && AspNetCore.DispatchedRequests.RequestOf(context.Element) is { } request)
        {
            return Request(context, spring, request);
        }

        return Handler(context, spring);
    }

    /// <summary>
    /// A Command's or Query's HTTP claim, or one on a field of it, read from the controller handler that dispatches the request:
    /// a mapped method passing one to a call, as it hands it to the request's handler (<c>placeOrder.handle(command)</c>,
    /// <c>getOrder.handle(new GetOrderQuery(id))</c>). Of several, the one named for it (<c>placeOrder</c> for
    /// <c>PlaceOrderCommand</c>). The route is the controller's <c>@RequestMapping</c> joined with the handler's, as a
    /// request's Http Settings give the whole of it; a field binds as the handler's parameter of its name, or its
    /// <c>@RequestBody</c> when it takes the request whole. The request's own type stays what its fields and result are read
    /// from. Left to ASP.NET Core when no Spring handler dispatches it and the code has ASP.NET Core too.
    /// </summary>
    private static ClaimReading? Request(ClaimContext context, SpringMvcCode spring, IElement element)
    {
        var what = element.SpecializationType.ToLowerInvariant();
        if (context.TypeOf(element) is not { } request)
        {
            return ClaimReading.CantVerify("unresolved", $"`{element.Name}`'s own type isn't in the code, so the handler that dispatches it can't be found.");
        }

        var dispatchers = spring.Controllers.Where(x => x != request)
            .SelectMany(controller => controller.Members
                .Where(x => x is { Kind: "method", IsStatic: false } && Mapped(x) && AspNetCore.DispatchedRequests.Dispatches(context.Code, controller, x, request))
                .Select(x => (Owner: controller, Handler: x)))
            .ToList();
        if (dispatchers.Count == 0 && context.Code.Get<AspNetCore.AspNetCoreCode>() is not null)
        {
            return null;
        }

        var named = dispatchers.Count == 1 ? dispatchers : dispatchers.Where(x => AspNetCore.DispatchedRequests.NamedFor(x.Handler.Name, element, request)).ToList();
        if (named is not [var (owner, handler)])
        {
            if (dispatchers.Count > 1)
            {
                return ClaimReading.CantVerify("ambiguous",
                    $"{dispatchers.Count} handlers dispatch `{request.Name}`, and none is named for it: {string.Join(", ", dispatchers.Select(x => $"`{x.Owner.Name}.{x.Handler.Name}`"))}.",
                    dispatchers[0].Handler.At, dispatchers.Select(x => x.Handler.At).ToList());
            }

            return context.Kind == "endpoint.exists"
                ? ClaimReading.Compared("absent", request.At, context.Expected == "absent",
                    $"`{element.Name}` isn't in the code as an endpoint: no Spring controller handler dispatches `{request.Name}`. The model states it in the {what}'s Http Settings. Add a mapped handler that passes it on, or remove its Http Settings.")
                : ClaimReading.CantVerify("unresolved", $"No Spring controller handler dispatches `{request.Name}`, so the code doesn't say how the {what} is served.", request.At);
        }

        switch (context.Kind)
        {
            case "endpoint.exists":
                return ClaimReading.Found(handler);
            case "operation.route":
            {
                var paths = SpringRoutes.Of(owner, handler).Select(x => x.Path.TrimStart('/')).Distinct(StringComparer.Ordinal).ToList();
                var at = handler.Attributes.FirstOrDefault(x => Verbs.ContainsKey(x.Name) || x.Name == "RequestMapping")?.At ?? handler.At;
                return paths is [var path]
                    ? ClaimReading.Stated(path, at)
                    : ClaimReading.CantVerify("unreadable", $"`{owner.Name}.{handler.Name}` is mapped to {string.Join(", ", paths.Select(x => $"`/{x}`"))}, not one route.", at);
            }
            case "security" or "security.roles" or "security.policy":
                return Reading(context.Kind, Decide(owner, handler, spring));
            default:
                return Handler(context, spring, handler);
        }
    }

    /// <summary>
    /// A claim read from the controller and handler its Service and Operation located, or from <paramref name="handler"/>, the
    /// one that dispatches a request.
    /// </summary>
    private static ClaimReading? Handler(ClaimContext context, SpringMvcCode spring, MemberNode? handler = null)
    {
        switch (context.Kind)
        {
            case "type.exists":
                return Controller(context, spring);
            case "operation.returns":
                return Returns(context);
            case "service.route":
            {
                var type = context.Type!;
                var mapping = type.Attributes.FirstOrDefault(x => x.Name == "RequestMapping");
                return Value(mapping is null ? null : Path(mapping), mapping?.At ?? type.At);
            }
            case "operation.verb":
            {
                var member = handler ?? context.Member!;
                if (member.Attributes.FirstOrDefault(x => Verbs.ContainsKey(x.Name)) is { } verb)
                {
                    return ClaimReading.Stated(Verbs[verb.Name], verb.At);
                }

                var request = member.Attributes.FirstOrDefault(x => x.Name == "RequestMapping");
                var methods = request?.Values.FirstOrDefault(x => x.Name == "method") is { } method
                    ? (method.Items.Count > 0 ? method.Items : [method]).Select(x => x.Text.Split('.')[^1]).ToList()
                    : [];
                return methods.Count switch
                {
                    0 => ClaimReading.Absent(request?.At ?? member.At),
                    1 => ClaimReading.Stated(methods[0], request!.At),
                    _ => ClaimReading.CantVerify("unreadable", $"`{member.Name}` is mapped to {string.Join(", ", methods)}, not one verb.", request!.At)
                };
            }
            case "operation.route":
            {
                // The handler's own path; the controller's @RequestMapping is service.route.
                var member = handler ?? context.Member!;
                var mapping = member.Attributes.FirstOrDefault(x => Verbs.ContainsKey(x.Name) || x.Name == "RequestMapping");
                return Value(mapping is null ? null : Path(mapping), mapping?.At ?? member.At);
            }
            case "parameter.source":
            {
                // Only a binding annotation states a source; Spring's inference for an unannotated parameter isn't read. A
                // request body is one per handler, whatever its Java name.
                var member = handler ?? context.Member!;
                var parameter = member.Parameters.FirstOrDefault(x => string.Equals(x.Name, context.Element.Name, StringComparison.OrdinalIgnoreCase))
                                ?? (context.Expected == "From Body" ? member.Parameters.FirstOrDefault(x => Binding(x) == "RequestBody") : null);
                var binding = parameter?.Attributes.FirstOrDefault(x => BindingSources.ContainsKey(x.Name));
                return Value(binding is null ? null : BindingSources[binding.Name], binding?.At ?? parameter?.At ?? member.At);
            }
            case "parameter.name":
            {
                // The name @RequestHeader or @RequestParam gives, as its name, value or first argument; without one Spring binds
                // by the parameter's own name, which the code doesn't state (decision 4).
                var member = handler ?? context.Member!;
                var parameter = member.Parameters.FirstOrDefault(x => string.Equals(x.Name, context.Element.Name, StringComparison.OrdinalIgnoreCase));
                var binding = parameter?.Attributes.FirstOrDefault(x => BindingSources.ContainsKey(x.Name));
                if (binding is null || (binding.Values.FirstOrDefault(x => x.Name is "name" or "value") ?? binding.Values.FirstOrDefault(x => x.Name is null)) is not { } name)
                {
                    return ClaimReading.Absent(binding?.At ?? parameter?.At ?? member.At);
                }

                var value = name.Literal ?? (context.Code.Types.FirstOrDefault(x => x.Members.Contains(member)) is { } owner ? context.Code.ConstantOf(name.Text, owner) : null);
                return value is not null
                    ? ClaimReading.Stated(value, binding.At)
                    : ClaimReading.CantVerify("unreadable", $"The code can't read `{name.Text}`, the name `@{binding.Name}` gives: it isn't a string constant of the in-scope code.", binding.At);
            }
            case "operation.parameters":
                return Parameters(context, spring);
            case "operation.status":
            {
                // @ResponseStatus(HttpStatus.CREATED) sets the status whatever the handler returns.
                var member = handler ?? context.Member!;
                var annotation = member.Attributes.FirstOrDefault(x => x.Name == "ResponseStatus");
                var named = annotation?.Values.FirstOrDefault(x => x.Name is "value" or "code" or null)?.Text ?? annotation?.Arguments.FirstOrDefault();
                (int, Span)? stated = Http.SuccessStatus.StatusOf(named) is { } status ? (status, annotation!.At) : null;
                return Http.SuccessStatus.Read(context, member, stated);
            }
            case "endpoint.exists":
                return Endpoint(context, spring);
            case "parameter.type" or "parameter.nullable" or "parameter.default":
                return Parameter(context, spring);
            default:
                return Secured(context, spring);
        }
    }

    /// <summary>The mapping annotations that make a controller's method a handler.</summary>
    private static bool Mapped(MemberNode member) => member.Attributes.Any(x => Verbs.ContainsKey(x.Name) || x.Name == "RequestMapping");

    /// <summary>
    /// An Operation's handler (<c>endpoint.exists</c>): its controller's method of its name in camel case, with a
    /// <c>*Mapping</c> annotation. A method without one isn't an endpoint, as an Operation without Http Settings states.
    /// </summary>
    private static ClaimReading? Endpoint(ClaimContext context, SpringMvcCode spring)
    {
        if (context.Type is not { } type || !spring.Controllers.Contains(type))
        {
            return null;
        }

        if (context.MemberOf(context.Element) is not { } member)
        {
            return ClaimReading.CantVerify("unresolved", $"`{type.Name}` has no one method that is `{context.Element.Name}`, so whether it is a handler isn't known.", type.At);
        }

        var modelled = context.Expected != "absent";
        if (!Mapped(member))
        {
            return ClaimReading.Compared("absent", member.At, !modelled,
                $"`{type.Name}.{member.Name}` isn't in the code as an endpoint: no `@GetMapping`, `@PostMapping`, `@PutMapping`, `@DeleteMapping`, `@PatchMapping` or `@RequestMapping` maps it. The model states it in the operation's Http Settings. Map it, or remove its Http Settings.");
        }

        return modelled
            ? ClaimReading.Found(member)
            : ClaimReading.Compared("present", member.At, false,
                $"`{type.Name}.{member.Name}` is mapped as an endpoint, and the Operation has no Http Settings, so the model says it isn't one. Give it Http Settings, or remove its mapping.");
    }

    /// <summary>
    /// A handler's parameter as Spring binds it: by its name, the name its binding annotation gives, or, for the request body,
    /// the <c>@RequestBody</c> one whatever its Java name. Its type; whether it may be null, which a primitive never is, an
    /// <c>Optional</c> or one marked <c>@Nullable</c> always is, and a bound one is when its annotation says <c>required = false</c> and gives no
    /// <c>defaultValue</c> (an unbound one is as the Java profile reads its type, the engine's rule); and the
    /// <c>defaultValue</c> its annotation gives, the only default Java can state. A method of any other type is left to the
    /// engine's rule.
    /// </summary>
    private static ClaimReading? Parameter(ClaimContext context, SpringMvcCode spring)
    {
        if (context.Member is not { } member || context.Owner(context.Element) is not { } operation || context.Owner(operation) is not { } service
            || context.TypeOf(service) is not { } owner || !spring.Controllers.Contains(owner))
        {
            return null;
        }

        var body = context.ClaimOn(context.Element, "parameter.source")?.Expected is { } source
            ? source == "From Body"
            : context.Element.TypeReference is { IsCollection: false, Element: IElement { SpecializationType: "DTO" or "Command" } };
        var parameter = member.Parameters.FirstOrDefault(x => string.Equals(x.Name, context.Element.Name, StringComparison.OrdinalIgnoreCase))
                        ?? member.Parameters.FirstOrDefault(x => Binding(x) is not (null or "RequestBody") && string.Equals(BoundName(x), context.Element.Name, StringComparison.OrdinalIgnoreCase))
                        ?? (body ? member.Parameters.FirstOrDefault(x => Binding(x) == "RequestBody") : null);
        if (parameter is null)
        {
            return null;
        }

        var binding = parameter.Attributes.FirstOrDefault(x => BindingSources.ContainsKey(x.Name));
        string? Named(string name) => binding?.Values.FirstOrDefault(x => x.Name == name) is { } value ? value.Literal ?? value.Text : null;
        switch (context.Kind)
        {
            case "parameter.type":
                return parameter.Type is { } type && context.ExpectedValue is ITypeReference model
                    ? ClaimReading.Compared(type.Text, parameter.At, context.TypeMatches(model, type))
                    : ClaimReading.CantVerify("notFound", $"`{member.Name}`'s `{parameter.Name}` has no type.", parameter.At);
            case "parameter.default":
                return Named("defaultValue") is { } defaultValue ? ClaimReading.Stated(defaultValue, binding!.At) : ClaimReading.Absent(binding?.At ?? parameter.At);
            default:
            {
                if (parameter.Type is { IsPredefinedValueType: true, IsArray: false })
                {
                    return ClaimReading.Stated("false", parameter.At);
                }

                // Spring treats an Optional, or a parameter marked @Nullable, as not required.
                if (parameter.Type is { Name: "Optional" } || JavaReader.MarkedNullable(parameter.Attributes))
                {
                    return ClaimReading.Stated("true", parameter.At);
                }

                if (binding is null)
                {
                    return null;
                }

                // Spring requires a bound parameter unless it says otherwise, and one with a default is never null.
                var optional = Named("required") == "false" && Named("defaultValue") is null;
                return ClaimReading.Stated(optional ? "true" : "false", binding.At);
            }
        }
    }

    private static ClaimReading Value(string? value, Span at) => value is null ? ClaimReading.Absent(at) : ClaimReading.Stated(value, at);

    /// <summary>
    /// A Service with HTTP settings is its controller: the <c>@RestController</c> or <c>@Controller</c> named for it, with
    /// <c>Service</c> replaced by <c>Controller</c>, or named as the Service is. Any other element, or a Service with no
    /// HTTP settings, is left to the engine's rule.
    /// </summary>
    private static ClaimReading? Controller(ClaimContext context, SpringMvcCode spring)
    {
        var element = context.Element;
        if (element.SpecializationType != "Service" || context.Claim.Designer != "Services"
            || !Has(element, "Http Service Settings") && !element.ChildElements.Any(x => Has(x, "Http Settings")))
        {
            return null;
        }

        var name = (element.Name.EndsWith("Service", StringComparison.Ordinal) ? element.Name[..^"Service".Length] : element.Name) + "Controller";
        var candidates = spring.Controllers.Where(x => x.Name == name).ToList();
        if (candidates.Count == 0)
        {
            candidates = spring.Controllers.Where(x => x.Name == element.Name).ToList();
        }

        return candidates.Count switch
        {
            1 => ClaimReading.Found(candidates[0]),
            0 => ClaimReading.Missing($"{context.Code.Files.Count} in-scope files", $"a `@RestController` class named `{name}`"),
            _ => ClaimReading.CantVerify("ambiguous", $"{candidates.Count} controllers are named `{name}`.", candidates[0].At, candidates.Select(x => x.At).ToList())
        };
    }

    /// <summary>
    /// A handler returning <c>ResponseEntity&lt;T&gt;</c> or <c>HttpEntity&lt;T&gt;</c> returns <c>T</c>, and
    /// <c>ResponseEntity&lt;Void&gt;</c> nothing. One returning <c>ResponseEntity&lt;Object&gt;</c> or <c>&lt;?&gt;</c> returns
    /// what it builds its successful responses with (<see cref="Built"/>). Any other return type is left to the engine's rule.
    /// </summary>
    private static ClaimReading? Returns(ClaimContext context)
    {
        if (context.Member is not { Type: { Name: "ResponseEntity" or "HttpEntity" } returns } member)
        {
            return null;
        }

        var body = returns.Arguments.FirstOrDefault();
        if (body is null or { Name: "Object" or "?" })
        {
            return Built(context, member, returns);
        }

        var same = context.ExpectedValue is ITypeReference model ? body.Name != "Void" && context.TypeMatches(model, body) : body.Name == "Void";
        return ClaimReading.Compared(returns.Text, member.At, same);
    }

    /// <summary>The <c>ResponseEntity</c> factories that build a successful response; the others build an error, which isn't modelled.</summary>
    private static readonly HashSet<string> Successes = ["ok", "of", "created", "accepted", "noContent"];

    /// <summary>The <c>HttpStatus</c> constants of a successful response, for <c>ResponseEntity.status(..)</c>.</summary>
    private static readonly HashSet<string> SuccessStatuses = ["OK", "CREATED", "ACCEPTED", "NO_CONTENT"];

    /// <summary>
    /// What a handler builds its successful responses with, each a chain from a <c>ResponseEntity</c> factory: the body
    /// <c>ok(x)</c> and <c>.body(x)</c> are given, <c>of(x)</c>'s <c>Optional</c> holds, or none for <c>.build()</c>. A response
    /// the code's own method builds and returns (<c>Http.created(x)</c>, whose body is <c>ResponseEntity.status(CREATED).body(body)</c>)
    /// is read the same way inside it, its parameter given what the call passes it; a helper building an error response
    /// (<c>Http.badRequest()</c>) isn't the operation's result.
    /// </summary>
    private static ClaimReading Built(ClaimContext context, MemberNode member, TypeRefNode returns)
    {
        var bodies = new List<(CallNode Call, ValueNode? Body)>();
        var controller = context.Owner(context.Element) is { } owner ? context.TypeOf(owner) : null;
        if (Collect(context.Code, controller ?? context.Type, member, null, null, bodies, 0) is { } unreadable)
        {
            return unreadable;
        }

        if (bodies.Count == 0)
        {
            return ClaimReading.CantVerify("unreadable", $"`{member.Name}` returns `{returns.Text}`, which doesn't state the type of its body.", member.At);
        }

        var types = new List<TypeRefNode?>();
        foreach (var (call, body) in bodies)
        {
            if (body is null)
            {
                types.Add(null);
                continue;
            }

            var type = body.IsKnown && body.Types is [var only] ? only : null;
            if (call is { Name: "of" } && type is { Name: "Optional", Arguments: [var held] })
            {
                type = held;
            }
            else if (call is { Name: "of" })
            {
                type = null;
            }

            if (type is null)
            {
                return ClaimReading.CantVerify("unresolved", $"The code doesn't say what `{body.Text}` is, so what `{member.Name}` returns isn't known.", call.At);
            }

            types.Add(type);
        }

        var same = types.All(x => context.ExpectedValue is ITypeReference model ? x is not null && context.TypeMatches(model, x) : x is null);
        var actual = string.Join(" or ", types.Select(x => x?.Text ?? "no body").Distinct());
        return ClaimReading.Compared($"{returns.Text} with {actual}", bodies[0].Call.At, same);
    }

    /// <summary>How deep the code's own response helpers are followed: a helper calling another is two.</summary>
    private const int MaxHelperDepth = 3;

    /// <summary>
    /// The successful responses <paramref name="method"/> builds, each with its body, into <paramref name="bodies"/>; in a
    /// helper (<paramref name="via"/> the handler's call to it), a body that is one of its parameters is what the call passes,
    /// and the call is where it points. A response this can't read is returned as can't verify.
    /// </summary>
    private static ClaimReading? Collect(CodeGraph code, TypeNode? type, MemberNode method, IReadOnlyList<ValueNode>? arguments, CallNode? via,
        List<(CallNode Call, ValueNode? Body)> bodies, int depth)
    {
        var chained = method.Calls.Select(x => x.On).OfType<CallNode>().ToHashSet();
        foreach (var call in method.Calls.Where(x => !chained.Contains(x)))
        {
            var factory = call;
            while (factory.On is { } on)
            {
                factory = on;
            }

            if (factory.Receiver?.Split('.')[^1] != "ResponseEntity")
            {
                if (type is not null && depth < MaxHelperDepth && call == factory)
                {
                    foreach (var (owner, helper) in Messaging.MessageCode.Bodies(code, type, call)
                                 .Where(x => x.Member.Type is { Name: "ResponseEntity" or "HttpEntity" }))
                    {
                        if (Collect(code, owner, helper, call.Arguments.Select(x => Given(x, arguments, method)).ToList(), via ?? call, bodies, depth + 1) is { } unreadable)
                        {
                            return unreadable;
                        }
                    }
                }

                continue;
            }

            if (!IsSuccess(factory))
            {
                continue;
            }

            var at = via ?? call;
            if (factory is { Name: "ok" or "of", Arguments: [var given] } && call == factory)
            {
                bodies.Add((at, Given(given, arguments, method)));
            }
            else if (call is { Name: "body", Arguments: [var body] })
            {
                var value = Given(body, arguments, method);
                bodies.Add((at, value.Text == "null" ? null : value));
            }
            else if (call.Name == "build")
            {
                bodies.Add((at, null));
            }
            else
            {
                return ClaimReading.CantVerify("unreadable", $"`{call.Text}` builds a response this extension doesn't read.", at.At);
            }
        }

        return null;
    }

    /// <summary>A value in a helper: one of its parameters, by name, is the argument its call passes; anything else is itself.</summary>
    private static ValueNode Given(ValueNode value, IReadOnlyList<ValueNode>? arguments, MemberNode method)
    {
        if (arguments is null)
        {
            return value;
        }

        var index = method.Parameters.ToList().FindIndex(x => x.Name == value.Text);
        return index >= 0 && index < arguments.Count ? arguments[index] : value;
    }

    /// <summary>A factory of a successful response: <c>ok</c>, <c>created</c>, ..., or <c>status(..)</c> of a 2xx status.</summary>
    private static bool IsSuccess(CallNode factory) =>
        Successes.Contains(factory.Name)
        || factory is { Name: "status", Arguments: [var status] }
        && (SuccessStatuses.Contains(status.Text.Split('.')[^1]) || int.TryParse(status.Text, out var code) && code is >= 200 and < 300);

    /// <summary>
    /// A controller handler's parameters as HTTP binds them, which is what an Operation's parameters state: the request body
    /// by its type, whatever its Java name, and the rest by the name they bind (<c>@RequestHeader("x-requestid")</c>, else
    /// the parameter's), in any order. What Spring injects (the servlet request, the principal) isn't part of the contract.
    /// A method of any other type is left to the engine's rule.
    /// </summary>
    private static ClaimReading? Parameters(ClaimContext context, SpringMvcCode spring)
    {
        if (context.Member is not { } member || context.Owner(context.Element) is not { } owner || context.TypeOf(owner) is not { } type
            || !spring.Controllers.Contains(type))
        {
            return null;
        }

        var code = member.Parameters.Where(Bound).ToList();
        var matched = new HashSet<ParameterNode>();
        var same = true;
        foreach (var parameter in context.Element.ChildElements.Where(x => x.SpecializationType == "Parameter"))
        {
            var body = context.ClaimOn(parameter, "parameter.source")?.Expected is { } source
                ? source == "From Body"
                : parameter.TypeReference is { IsCollection: false, Element: IElement { SpecializationType: "DTO" or "Command" } };
            // A DTO or command may be a form object (@ModelAttribute, or unannotated) rather than the request body.
            var bound = (body ? code.FirstOrDefault(x => Binding(x) == "RequestBody") : null)
                        ?? code.FirstOrDefault(x => Binding(x) != "RequestBody" && !matched.Contains(x) && string.Equals(BoundName(x), parameter.Name, StringComparison.OrdinalIgnoreCase));
            // A parameter.type claim compares its parameter's type, so a mismatch is one finding.
            same &= bound is { Type: { } boundType } && matched.Add(bound) && parameter.TypeReference is { Element: not null } model
                    && (context.ClaimOn(parameter, "parameter.type") is not null || context.TypeMatches(model, boundType));
        }

        same &= matched.Count == code.Count;
        return ClaimReading.Compared(string.Join(", ", code.Select(x => $"{x.Name}: {x.Type?.Text ?? "?"}")), member.At, same);
    }

    /// <summary>
    /// Whether a handler's parameter is one the request binds, as an Operation's Parameter states it: one with a binding
    /// annotation, a <c>@ModelAttribute</c> form object, or one Spring binds without an annotation (any type it doesn't
    /// inject), whatever validation or nullability annotations it also has. Another annotation (<c>@AuthenticationPrincipal</c>,
    /// <c>@SessionAttribute</c>) resolves it from elsewhere.
    /// </summary>
    private static bool Bound(ParameterNode parameter) =>
        Binding(parameter) is not null
        || parameter.Attributes.Any(x => x.Name == "ModelAttribute")
        || parameter.Attributes.All(x => Markers.Contains(x.Name)) && !Injected.Contains(parameter.Type?.Name ?? "");

    /// <summary>The binding annotation's name, less the package: <c>PathVariable</c>, <c>RequestBody</c>; null when none.</summary>
    private static string? Binding(ParameterNode parameter) => parameter.Attributes.FirstOrDefault(x => BindingSources.ContainsKey(x.Name))?.Name;

    /// <summary>The name a parameter binds: its annotation's <c>name</c>, <c>value</c> or first argument, else its own.</summary>
    private static string BoundName(ParameterNode parameter)
    {
        var binding = parameter.Attributes.FirstOrDefault(x => BindingSources.ContainsKey(x.Name));
        return binding?.Named.GetValueOrDefault("name") ?? binding?.Named.GetValueOrDefault("value") ?? binding?.Arguments.FirstOrDefault() ?? parameter.Name;
    }

    /// <summary>The security annotations Spring reads from a handler or its controller.</summary>
    private static readonly HashSet<string> SecurityAnnotations = ["PreAuthorize", "Secured", "RolesAllowed", "PermitAll", "DenyAll"];

    /// <summary>
    /// How Spring secures a handler (<c>security</c>, <c>security.roles</c>, <c>security.policy</c>): its own security
    /// annotations, else its controller's, as a method's override its class's. <c>@PreAuthorize("permitAll()")</c> and
    /// <c>@PermitAll</c> are anonymous (<c>Unsecured</c>); any other <c>@PreAuthorize</c>, <c>@Secured</c>,
    /// <c>@RolesAllowed</c> or <c>@DenyAll</c> secures it; with none, Spring Security's central URL rules decide it
    /// (<see cref="Central"/>), and with none of those either it is <c>None</c>. Roles are <c>hasRole</c>'s and
    /// <c>hasAnyRole</c>'s, <c>@Secured</c>'s and <c>@RolesAllowed</c>'s, without Spring's <c>ROLE_</c> prefix; another
    /// expression is a house extension's to read. Spring Security names no policies, so a modelled Policy is never stated.
    /// </summary>
    private static ClaimReading? Secured(ClaimContext context, SpringMvcCode spring)
    {
        if (context.Member is not { } member || context.Owner(context.Element) is not { } service || context.TypeOf(service) is not { } owner
            || !spring.Controllers.Contains(owner))
        {
            return null;
        }

        return Reading(context.Kind, Decide(owner, member, spring));
    }

    /// <summary>A security decision as the reading of a <c>security</c>, <c>security.roles</c> or <c>security.policy</c> claim.</summary>
    internal static ClaimReading Reading(string kind, SpringSecurityDecision decision)
    {
        if (decision.Unreadable is not null)
        {
            return ClaimReading.CantVerify("unreadable", decision.Unreadable, decision.At);
        }

        switch (kind)
        {
            case "security":
                return decision.Security == "None" ? ClaimReading.Absent(decision.At, "None") : ClaimReading.Stated(decision.Security!, decision.At);
            case "security.policy":
                return ClaimReading.Absent(decision.At);
        }

        if (decision.RolesUnreadable is not null)
        {
            return ClaimReading.CantVerify("unreadable", decision.RolesUnreadable, decision.At);
        }

        return decision.Roles.Count == 0 ? ClaimReading.Absent(decision.At) : ClaimReading.Stated(string.Join(", ", decision.Roles), decision.At);
    }

    /// <summary>
    /// How Spring secures a handler: its own security annotations, else its controller's, else Spring Security's central URL
    /// rules (<see cref="Central"/>), else nothing (<c>None</c>).
    /// </summary>
    internal static SpringSecurityDecision Decide(TypeNode owner, MemberNode member, SpringMvcCode spring)
    {
        var annotations = new[] { member.Attributes, (IReadOnlyList<AttributeNode>)owner.Attributes }
            .Select(x => x.Where(a => SecurityAnnotations.Contains(a.Name) && (a.Name != "PreAuthorize" || a.Arguments.Count > 0)).ToList())
            .FirstOrDefault(x => x.Count > 0) ?? [];
        if (annotations.Count == 0)
        {
            return spring.Security.Chains.Count > 0 ? Central(owner, member, spring.Security) : new SpringSecurityDecision("None", [], member.At);
        }

        var permitAll = annotations.FirstOrDefault(x => x.Name == "PermitAll" || x.Name == "PreAuthorize" && x.Arguments[0].Trim() == "permitAll()");
        if (permitAll is not null)
        {
            return new SpringSecurityDecision("Unsecured", [], permitAll.At);
        }

        var secured = annotations[0];
        var expression = secured.Name == "PreAuthorize" ? secured.Arguments[0].Trim() : null;
        if (secured.Name == "DenyAll" || expression == "isAuthenticated()")
        {
            return new SpringSecurityDecision("Secured", [], secured.At);
        }

        IEnumerable<string> roles;
        if (expression is not null)
        {
            if (HasRole.Match(expression) is not { Success: true } match)
            {
                return new SpringSecurityDecision("Secured", [], secured.At, RolesUnreadable: $"`@PreAuthorize(\"{expression}\")` isn't a role check this extension reads.");
            }

            roles = Quoted.Matches(match.Groups["roles"].Value).Select(x => x.Groups["value"].Value);
        }
        else
        {
            roles = secured.Values.SelectMany(x => x.Items.Count > 0 ? x.Items : [x]).Select(x => x.Literal ?? x.Text);
        }

        return new SpringSecurityDecision("Secured", roles.Select(x => x.StartsWith("ROLE_", StringComparison.Ordinal) ? x["ROLE_".Length..] : x).ToList(), secured.At);
    }

    /// <summary>
    /// How Spring Security's central rules secure a handler with no security annotation of its own or its controller's: the
    /// rule that first matches each verb and path it is mapped to (<see cref="SpringSecurityRules"/>). <c>permitAll()</c> is
    /// <c>Unsecured</c>; <c>authenticated()</c>, <c>hasRole</c> and the like are <c>Secured</c>, with their roles. A handler no
    /// rule covers is <c>None</c>, as with no rules at all; one whose paths different rules decide, or that a rule decides in a
    /// way the model can't state (<c>denyAll()</c>, <c>access(...)</c>), can't be verified.
    /// </summary>
    private static SpringSecurityDecision Central(TypeNode controller, MemberNode member, SpringSecurityRules security) =>
        Central(SpringRoutes.Of(controller, member).Select(x => (x.Verb, x.Path)).ToList(), member.Name, member.At, security);

    /// <summary>What the central rules decide for every verb and path a handler or a page answers on.</summary>
    internal static SpringSecurityDecision Central(IReadOnlyList<(string Verb, string Path)> requests, string name, Span at, SpringSecurityRules security)
    {
        var decided = requests.Select(x => security.For(x.Verb, x.Path)).ToList();
        if (decided.Count == 0 || decided.All(x => x is null))
        {
            return new SpringSecurityDecision("None", [], at);
        }

        var rule = decided.FirstOrDefault(x => x is not null)!;
        if (decided.Any(x => x is null || x.Security is null || x.Security != rule.Security))
        {
            var unstated = decided.FirstOrDefault(x => x is not null && x.Security is null);
            return new SpringSecurityDecision(null, [], (unstated ?? rule).At, unstated is not null
                ? $"Spring Security's `{unstated.Access}()` rule decides `{name}`, which the Secured and Unsecured stereotypes can't state."
                : $"Spring Security's rules decide `{name}`'s paths differently, so no one security states them all.");
        }

        return decided.Any(x => x!.Roles is null)
            ? new SpringSecurityDecision(rule.Security, [], rule.At, RolesUnreadable: $"Spring Security's rule for `{name}` requires an authority that isn't a role.")
            : new SpringSecurityDecision(rule.Security, decided.SelectMany(x => x!.Roles!).Distinct().ToList(), rule.At);
    }

    /// <summary>
    /// A mapping's path: its first positional argument, or its <c>value</c> or <c>path</c>; the first of a list. Read without
    /// its leading <c>/</c>, as a route template is written: <c>/api/orders</c> is <c>api/orders</c>.
    /// </summary>
    private static string? Path(AttributeNode mapping)
    {
        var value = mapping.Values.FirstOrDefault(x => x.Name is null or "value" or "path");
        var path = value is null ? null : value.Items.Count > 0 ? value.Items[0].Literal ?? value.Items[0].Text : value.Literal ?? value.Text;
        return path?.TrimStart('/');
    }

    private static bool Has(IElement element, string stereotype) => element.Stereotypes.Any(x => x.Name == stereotype);
}
