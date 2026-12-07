using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.AspNetCore;

/// <summary>
/// A Service whose own type is an application service, neither a controller nor a Minimal API router, is served over HTTP by
/// the controller whose actions delegate to it: they call its methods, on its class or an interface the class implements
/// (<c>ProductController</c>'s <c>_appService.CreateProduct(...)</c> on <c>IProductService</c>, which <c>ProductService</c>
/// implements). The Service's HTTP claims are read there (<see cref="ClaimContext.Seeing"/>): its route and versions from the
/// controller, each Operation's from the action that calls its method, else the controller's action of its name. The
/// Service's own type stays what its operations' signatures, invocations and entity actions are read from.
/// </summary>
internal static class ServedServices
{
    private sealed class Cache
    {
        public Dictionary<TypeNode, TypeNode?> Controllers { get; } = new(ReferenceEqualityComparer.Instance);
    }

    /// <summary>The Service a claim is about: the Service itself, its Operation's, or its Operation's Parameter's.</summary>
    public static IElement? ServiceOf(ClaimContext context)
    {
        IElement? element = context.Element;
        for (var depth = 0; element is not null && depth < 3; depth++, element = element.ParentElement)
        {
            if (element.SpecializationType == "Service")
            {
                return element;
            }

            if (element.SpecializationType is not ("Operation" or "Parameter"))
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// The one controller whose actions call the service's methods most, on its class or its interfaces; null when no
    /// controller calls it, or several call it equally.
    /// </summary>
    public static TypeNode? ControllerOf(CodeGraph code, TypeNode service)
    {
        if (code.Get<Cache>() is not { } cache)
        {
            code.Set(cache = new Cache());
        }

        if (cache.Controllers.TryGetValue(service, out var known))
        {
            return known;
        }

        var contracts = Contracts(code, service);
        var callers = code.Types
            .Where(x => !contracts.Contains(x) && AspNetCoreClaims.IsController(code, x))
            .Select(x => (Controller: x, Actions: x.Members.Count(m => m.Kind == "method" && Delegates(code, x, m, contracts, null))))
            .Where(x => x.Actions > 0)
            .ToList();
        var most = callers.Count == 0 ? 0 : callers.Max(x => x.Actions);
        return cache.Controllers[service] = callers.Where(x => x.Actions == most).ToList() is [var only] ? only.Controller : null;
    }

    /// <summary>
    /// The controller's action that serves an Operation: the one that calls the service's method, else, of several that do or
    /// none, its action of the Operation's name. Null when it has none, or when several call the method and none has its name
    /// (<see cref="Calling"/> says which).
    /// </summary>
    public static MemberNode? ActionOf(CodeGraph code, TypeNode controller, TypeNode service, MemberNode? method, string operation)
    {
        var actions = controller.Members.Where(x => x.Kind == "method").ToList();
        if (method is not null && Calling(code, controller, service, method) is { Count: > 0 } calling)
        {
            return calling is [var only] ? only : calling.FirstOrDefault(x => x.Name == operation);
        }

        return actions.Where(x => x.Name == operation).ToList() is [var named] ? named : null;
    }

    /// <summary>The controller's actions that call the service's method, on its class or one of its contracts, in declaration order.</summary>
    public static IReadOnlyList<MemberNode> Calling(CodeGraph code, TypeNode controller, TypeNode service, MemberNode method)
    {
        var contracts = Contracts(code, service);
        return controller.Members.Where(x => x.Kind == "method" && Delegates(code, controller, x, contracts, method)).ToList();
    }

    /// <summary>
    /// The model serves the Service over HTTP: its Http Service Settings, or an Operation's Http Settings. Only then is it read
    /// at a controller; one without either, such as a business class a separately modelled controller calls, states nothing
    /// about endpoints (as <c>Endpoints</c> claims none of it).
    /// </summary>
    public static bool ServesHttp(ModelContext model, IElement service) =>
        model.HasStereotype(service, "Http Service Settings")
        || service.ChildElements.Any(x => x.SpecializationType == "Operation" && model.HasStereotype(x, "Http Settings"));

    /// <summary>The service's class and the in-scope types it derives from or implements.</summary>
    private static HashSet<TypeNode> Contracts(CodeGraph code, TypeNode service) =>
        new(new[] { service }.Concat(code.Bases(service)), ReferenceEqualityComparer.Instance);

    /// <summary>The action calls a method of the service, on one of its contracts: <paramref name="method"/>, or any.</summary>
    private static bool Delegates(CodeGraph code, TypeNode controller, MemberNode action, IReadOnlySet<TypeNode> contracts, MemberNode? method) =>
        action.Calls.Any(call => code.Targets(call.Name, call.Receiver, call.ReceiverType, call.Arguments.Count, controller)
            .Any(target => contracts.Contains(target.Type)
                           && (method is null || target.Member == method || target.Member.Name == method.Name && target.Member.Parameters.Count == method.Parameters.Count)));
}
