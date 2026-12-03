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

        var names = new[] { element.Name, request.Name }.SelectMany(x => Suffixes.Where(s => x.EndsWith(s, StringComparison.Ordinal) && x.Length > s.Length).Select(s => x[..^s.Length]).Append(x))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return dispatchers.Where(x => names.Contains(x.Handler.Name) || names.Contains(x.Endpoint?.Handler ?? "") || x.Handler.Name.EndsWith("Async", StringComparison.Ordinal) && names.Contains(x.Handler.Name[..^"Async".Length]))
            .ToList() is [var named] ? named : null;
    }

    /// <summary>The handler passes the request to a call: an argument the code says is one.</summary>
    private static bool Dispatches(CodeGraph code, TypeNode owner, MemberNode handler, TypeNode request) =>
        handler.Calls.Any(call => call.Arguments.Any(argument => argument.Types.Any(type => ReferenceEquals(code.TypeFor(type, owner), request))));
}
