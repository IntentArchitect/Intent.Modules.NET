using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.Common.DriftEngine.Stacks.AspNetCore;

/// <summary>
/// A Command or Query of the Services designer with Http Settings is served over HTTP by the endpoint that dispatches it: a
/// controller action or a Minimal API handler that passes one to a call, as it hands it to its mediator or bus
/// (<c>_mediator.Send(new ActivateProductCommand(id), cancellationToken)</c>, <c>sender.Send(command)</c>,
/// <c>bus.InvokeAsync(query)</c>). The request's HTTP claims are read there, as an Operation's are read from its action; the
/// request's own type stays what its fields, handler and result are read from. Of several endpoints that dispatch it, the one
/// named for it is (<c>ActivateProduct</c> for <c>ActivateProductCommand</c>).
/// </summary>
internal static class DispatchedRequests
{
    private static readonly string[] Suffixes = ["Command", "Query"];

    private sealed class Cache
    {
        public Dictionary<TypeNode, List<(TypeNode Owner, MemberNode Handler, MinimalEndpoint? Endpoint)>> Dispatchers { get; } = new(ReferenceEqualityComparer.Instance);
    }

    /// <summary>The element is a request the Services designer models: a Command or a Query.</summary>
    public static bool IsRequest(IElement element) => element.SpecializationType is "Command" or "Query";

    /// <summary>The request a claim is about: the element itself, or the Command or Query a field of it is of; null for anything else.</summary>
    public static IElement? RequestOf(IElement element) =>
        IsRequest(element) ? element
        : element.SpecializationType == "DTO-Field" && element.ParentElement is { } parent && IsRequest(parent) ? parent
        : null;

    /// <summary>
    /// What binds a request's field in the handler that dispatches it: the handler's parameter of the field's name, without case
    /// (<c>[FromRoute] Guid id</c> for the field <c>Id</c>, handed to <c>new ActivateProductCommand(id)</c>); else its parameter
    /// that is the request itself (<c>[FromBody] CreateProductCommand command</c>), with the request's property of the field's
    /// name, whose own binding attribute (<c>[FromQuery(Name = "page")]</c>) overrides the parameter's. Null when neither is.
    /// </summary>
    public static (ParameterNode Parameter, MemberNode? Property)? BindingOf(CodeGraph code, TypeNode owner, MemberNode handler, TypeNode request, string field)
    {
        if (handler.Parameters.FirstOrDefault(x => string.Equals(x.Name.TrimStart('@'), field, StringComparison.OrdinalIgnoreCase)) is { } named)
        {
            return (named, null);
        }

        if (handler.Parameters.FirstOrDefault(x => x.Type is { } type && ReferenceEquals(code.TypeFor(type, owner), request)) is not { } whole)
        {
            return null;
        }

        var property = new[] { request }.Concat(code.Bases(request)).SelectMany(code.MembersOf)
            .FirstOrDefault(x => x.Kind is "property" or "field" && string.Equals(x.Name, field, StringComparison.OrdinalIgnoreCase));
        return (whole, property);
    }

    /// <summary>
    /// The endpoints that dispatch the request: each controller action, public and of an instance, and each Minimal API handler
    /// that passes one to a call, with the controller or router it is of. A Minimal API endpoint has its mapping.
    /// </summary>
    public static IReadOnlyList<(TypeNode Owner, MemberNode Handler, MinimalEndpoint? Endpoint)> Of(CodeGraph code, TypeNode request)
    {
        if (code.Get<Cache>() is not { } cache)
        {
            code.Set(cache = new Cache());
        }

        if (cache.Dispatchers.TryGetValue(request, out var known))
        {
            return known;
        }

        var found = new List<(TypeNode Owner, MemberNode Handler, MinimalEndpoint? Endpoint)>();
        foreach (var controller in code.Types.Where(x => x != request && AspNetCoreClaims.IsController(code, x)))
        {
            found.AddRange(controller.Members
                .Where(x => x is { Kind: "method", Access: "public", IsStatic: false } && x.Attributes.All(a => a.Name != "NonAction") && Dispatches(code, controller, x, request))
                .Select(x => (controller, x, (MinimalEndpoint?)null)));
        }

        foreach (var endpoint in code.Get<MinimalApiModel>()?.Endpoints ?? [])
        {
            if (code.Types.FirstOrDefault(x => x.Name == endpoint.Router) is not { } router)
            {
                continue;
            }

            var handler = endpoint.Lambda ?? (router.Members.Where(x => x is { Kind: "method" } && x.Name == endpoint.Handler).ToList() is [var method] ? method : null);
            if (handler is not null && Dispatches(code, router, handler, request))
            {
                found.Add((router, handler, endpoint));
            }
        }

        return cache.Dispatchers[request] = found;
    }

    /// <summary>The one endpoint that dispatches the request, else the one of several named for it; null for none, or several none of which is.</summary>
    public static (TypeNode Owner, MemberNode Handler, MinimalEndpoint? Endpoint)? Endpoint(CodeGraph code, TypeNode request, IElement element)
    {
        var dispatchers = Of(code, request);
        if (dispatchers is [var only])
        {
            return only;
        }

        return dispatchers.Where(x => NamedFor(x.Handler.Name, element, request) || x.Endpoint?.Handler is { } named && NamedFor(named, element, request))
            .ToList() is [var one] ? one : null;
    }

    /// <summary>
    /// A handler's name is the request's, without case and without its <c>Command</c> or <c>Query</c> suffix or the handler's
    /// <c>Async</c> one: <c>ActivateProduct</c>, <c>activateProduct</c> or <c>ActivateProductAsync</c> for <c>ActivateProductCommand</c>.
    /// </summary>
    public static bool NamedFor(string handler, IElement element, TypeNode request)
    {
        var names = new[] { element.Name, request.Name }.SelectMany(x => Suffixes.Where(s => x.EndsWith(s, StringComparison.Ordinal) && x.Length > s.Length).Select(s => x[..^s.Length]).Append(x))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return names.Contains(handler) || handler.EndsWith("Async", StringComparison.Ordinal) && names.Contains(handler[..^"Async".Length]);
    }

    /// <summary>The handler passes the request to a call: an argument the code says is one.</summary>
    public static bool Dispatches(CodeGraph code, TypeNode owner, MemberNode handler, TypeNode request) =>
        handler.Calls.Any(call => call.Arguments.Any(argument => argument.Types.Any(type => ReferenceEquals(code.TypeFor(type, owner), request))));
}
