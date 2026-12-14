#nullable enable
using Intent.Metadata.Models;
using Intent.Modelers.Services.CQRS.Api;
using Intent.Modules.Common.CSharp.Templates;

namespace Intent.Modules.Application.Cqrs.Shared;

/// <summary>
/// The constraint a dispatcher puts on a generic request's wrapped-request parameter (<c>T</c> in
/// <c>IdentifiedCommand&lt;T, R&gt;</c>, a generic parameter typing a single-valued property), or <c>null</c> for none.
/// </summary>
internal delegate string? CqrsGenericConstraintRule(ICSharpTemplate template, IElement request);

/// <summary>
/// The constraint convention of each dispatcher, in one place. A dispatcher's templates and its FluentValidation
/// satellite both use the same rule, because a type that refers to the open request (<c>IdentifiedCommand&lt;T, R&gt;</c>)
/// must declare exactly the constraints the request declares, or it doesn't compile (CS0314).
/// </summary>
internal static class CqrsGenericConstraintRules
{
    /// <summary><c>IRequest&lt;R&gt;</c>, or <c>IRequest</c> when the request returns nothing.</summary>
    public static string? MediatR(ICSharpTemplate template, IElement request)
    {
        var responseType = CqrsGenericRequestHelpers.GetResponseTypeName(template, request);
        var requestInterface = template.UseType("MediatR.IRequest");
        return responseType != null ? $"{requestInterface}<{responseType}>" : requestInterface;
    }

    /// <summary>
    /// <c>ICommand&lt;R&gt;</c> (or <c>ICommand</c> when it returns nothing) for a Command, <c>IQuery&lt;R&gt;</c> for a
    /// Query: the wrapped request must be dispatchable by <c>ISender.Send</c>. Only the constraint refers to Mediator;
    /// the open types themselves carry no Mediator interface (see the Mediator module's CONTEXT.md).
    /// </summary>
    public static string? Mediator(ICSharpTemplate template, IElement request)
    {
        var responseType = CqrsGenericRequestHelpers.GetResponseTypeName(template, request);
        if (request.SpecializationTypeId == QueryModel.SpecializationTypeId)
        {
            return $"{template.UseType("Mediator.IQuery")}<{responseType}>";
        }

        var commandInterface = template.UseType("Mediator.ICommand");
        return responseType != null ? $"{commandInterface}<{responseType}>" : commandInterface;
    }

    /// <summary>None: <c>IMessageBus.InvokeAsync&lt;R&gt;(object)</c> takes any message.</summary>
    public static string? Wolverine(ICSharpTemplate template, IElement request)
    {
        return null;
    }
}
