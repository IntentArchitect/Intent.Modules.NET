using Intent.Metadata.Models;
using Intent.Modules.Application.Cqrs.Shared;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;

namespace Intent.Modules.Application.MediatR.Templates;

/// <summary>
/// How this module generates a generic Command or Query and its closed uses, for other modules that generate a type
/// referring to one. A type that refers to the open request (<c>IdentifiedCommand&lt;T, R&gt;</c>) must declare the same
/// generic parameters and constraints the request declares, or it doesn't compile (CS0314). Use this API instead of
/// repeating the constraint convention. The implementation is the <c>Intent.Modules.Application.Cqrs.Shared</c> source
/// project, which modules in this repository can import directly.
/// </summary>
public static class CqrsGenericRequests
{
    /// <summary>
    /// The request's generic parameter list, e.g. <c>&lt;T, R&gt;</c>, or an empty string when the request isn't
    /// generic. Append it to <c>GetTypeName(TemplateId, model)</c>, which returns the bare class name.
    /// </summary>
    public static string GetGenericTypeParameterList(IElement request)
    {
        return CqrsGenericRequestHelpers.GetGenericTypeParameterList(request);
    }

    /// <summary>
    /// Adds the request's generic parameters to <paramref name="class"/>, with the constraints the request declares:
    /// a generic parameter typing a single-valued property is the wrapped request, constrained to
    /// <c>IRequest&lt;TResponse&gt;</c> (or <c>IRequest</c> when the request returns nothing). Does nothing for a
    /// request that isn't generic.
    /// </summary>
    public static void AddGenericParameters(ICSharpTemplate template, CSharpClass @class, IElement request)
    {
        CqrsGenericRequestHelpers.AddGenericParameters(template, @class, request, CqrsGenericConstraintRules.MediatR);
    }

    /// <summary>
    /// The generic Command or Query that <paramref name="request"/> closes, or <c>null</c> when it isn't a closed use.
    /// A closed use inherits a generic request of the same kind with every type argument set
    /// (<c>ShipOrderIdentifiedCommand</c> inherits <c>IdentifiedCommand&lt;ShipOrderCommand, bool&gt;</c>).
    /// </summary>
    public static IElement? GetClosedBase(IElement request)
    {
        return CqrsGenericRequestHelpers.GetClosedUse(request)?.Base;
    }

    /// <summary>
    /// The type arguments a closed use closes its base with, in the order the base declares its generic parameters,
    /// e.g. <c>ShipOrderCommand, bool</c>. <c>null</c> when <paramref name="request"/> isn't a closed use. The
    /// arguments are usually Commands or Queries, so the calling template needs them as type sources.
    /// </summary>
    public static string? GetClosedTypeArguments(ICSharpTemplate template, IElement request)
    {
        var closedUse = CqrsGenericRequestHelpers.GetClosedUse(request);
        return closedUse == null ? null : CqrsGenericRequestHelpers.GetClosedTypeArguments(template, closedUse);
    }
}
