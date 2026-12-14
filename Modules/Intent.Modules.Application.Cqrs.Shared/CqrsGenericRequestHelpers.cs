#nullable enable
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modelers.Services.Api;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;

namespace Intent.Modules.Application.Cqrs.Shared;

/// <summary>
/// Generic Commands and Queries (<c>IdentifiedCommand&lt;T, R&gt;</c>) and their closed uses
/// (<c>ShipOrderIdentifiedCommand</c> inheriting <c>IdentifiedCommand&lt;ShipOrderCommand, bool&gt;</c>), for every
/// dispatcher module (MediatR, Mediator, Wolverine) and its FluentValidation satellite. Each dispatcher supplies its own
/// <see cref="CqrsGenericConstraintRule"/> from <see cref="CqrsGenericConstraintRules"/>.
/// </summary>
internal static class CqrsGenericRequestHelpers
{
    private const string GenericTypeSpecializationType = "Generic Type";

    /// <summary>
    /// The generic parameter list of a generic Command or Query, e.g. <c>&lt;T, R&gt;</c>, or an empty string when the
    /// request is not generic. <c>GetTypeName(TemplateId, model)</c> returns the bare class name, so a reference to the
    /// open request (from its handler or validator) appends this.
    /// </summary>
    public static string GetGenericTypeParameterList(IElement request)
    {
        var list = request.GenericTypes.Select(x => x.Name).ToList();
        return list.Count == 0 ? string.Empty : $"<{string.Join(", ", list)}>";
    }

    /// <summary>
    /// Adds the request's generic parameters to <paramref name="class"/> and constrains the ones the convention treats as
    /// the wrapped request (a generic parameter that types a single-valued property of the request) with the
    /// dispatcher's <paramref name="constraintRule"/>. Every other generic parameter, including one that types a
    /// collection property, is left unconstrained. Does nothing for a request that isn't generic.
    /// </summary>
    public static void AddGenericParameters(
        ICSharpTemplate template,
        CSharpClass @class,
        IElement request,
        CqrsGenericConstraintRule constraintRule)
    {
        if (!request.GenericTypes.Any())
        {
            return;
        }

        var wrapped = GetWrappedRequestGenericTypes(request);
        var constraint = wrapped.Count > 0 ? constraintRule(template, request) : null;
        foreach (var genericType in request.GenericTypes.Select(x => x.Name))
        {
            @class.AddGenericParameter(genericType, out var parameter);
            if (constraint != null && wrapped.Contains(genericType))
            {
                @class.AddGenericTypeConstraint(parameter, c => c.AddType(constraint));
            }
        }
    }

    /// <summary>
    /// The C# name of a Command's or Query's response type, or <c>null</c> when it has none.
    /// A response typed with one of the request's own generic parameters (<c>IdentifiedCommand&lt;T, R&gt; : R</c>) is
    /// resolved from the request's generic types by id, without reading <see cref="ITypeReference.Element"/>: Intent
    /// can't load an element's type reference to its own generic parameter, and reading it throws
    /// "Failed to find type-reference element" (an Operation returning its own <c>T</c> fails the same way).
    /// </summary>
    public static string? GetResponseTypeName(ICSharpTemplate template, IElement request)
    {
        var typeReference = request.TypeReference;
        if (typeReference == null || string.IsNullOrEmpty(typeReference.ElementId))
        {
            return null;
        }

        var ownGenericType = request.GenericTypes.FirstOrDefault(x => x.Id == typeReference.ElementId);
        if (ownGenericType == null)
        {
            return template.GetTypeName(typeReference);
        }

        var name = typeReference.IsNullable ? $"{ownGenericType.Name}?" : ownGenericType.Name;
        return typeReference.IsCollection ? $"{template.UseType("System.Collections.Generic.List")}<{name}>" : name;
    }

    /// <summary>
    /// A generic request's handler is emitted <c>abstract</c>. No dispatcher dispatches the open request on its own, so
    /// each closed use subclasses it. Hand-added abstract hooks survive, because the class is Merge mode.
    /// </summary>
    public static void MakeAbstractWhenGeneric(CSharpClass @class, IElement request)
    {
        if (request.GenericTypes.Any())
        {
            @class.Abstract();
        }
    }

    /// <summary>
    /// Whether the request declares generic types of its own (<c>IdentifiedCommand&lt;T, R&gt;</c>). Such a request, and
    /// its handler, carry no dispatcher interface: only its closed uses do. Were the open handler to implement the
    /// dispatcher's handler interface for the open request, every closed use would inherit it, so two closed uses with
    /// the same type arguments would both handle <c>IdentifiedCommand&lt;ShipOrderCommand, bool&gt;</c>: MediatR's
    /// registration then throws <c>AmbiguousMatchException</c>, and Wolverine runs both handlers.
    /// </summary>
    public static bool IsGeneric(IElement request)
    {
        return request.GenericTypes.Any();
    }

    /// <summary>
    /// A generic request's handler is a base for its closed uses' handlers, so its constructor is <c>protected</c>.
    /// </summary>
    public static void MakeProtectedWhenGeneric(CSharpConstructor ctor, IElement request)
    {
        if (IsGeneric(request))
        {
            ctor.Protected();
        }
    }

    /// <summary>
    /// A generic request's <c>Handle</c> is <c>protected</c>: only its closed uses' handlers call it, through
    /// <c>base.Handle</c>. Wolverine discovers handlers by their public methods, so a public one would be inherited by
    /// every closed use's handler as a handler for the open request closed with its type arguments.
    /// </summary>
    public static void MakeProtectedWhenGeneric(CSharpClassMethod method, IElement request)
    {
        if (IsGeneric(request))
        {
            method.Protected();
        }
    }

    /// <summary>
    /// A Command or Query that inherits a generic one of the same kind declares a closed use of it
    /// (<c>ShipOrderIdentifiedCommand</c> inherits <c>IdentifiedCommand&lt;ShipOrderCommand, bool&gt;</c>). Returns
    /// <c>null</c> for any other request. <c>Intent.Modelers.Services.CQRS</c> validates the shape: one generic base of
    /// the same kind, every type argument set, no chaining. A base of the other kind (a Query inheriting a Command) is
    /// ignored rather than generated: the designer reports it as an error, and treating it as a closed use would look
    /// up the base's templates under the wrong kind and stop the Software Factory run.
    /// </summary>
    public static ClosedUse? GetClosedUse(IElement request)
    {
        var baseEnd = request.AssociatedElements.FirstOrDefault(x =>
            x.Association.SpecializationTypeId == GeneralizationModel.SpecializationTypeId && x.IsTargetEnd());
        if (baseEnd?.TypeReference?.Element is not IElement @base ||
            !@base.GenericTypes.Any() ||
            @base.SpecializationTypeId != request.SpecializationTypeId)
        {
            return null;
        }

        return new ClosedUse(@base, baseEnd.TypeReference);
    }

    /// <summary>
    /// The type arguments a closed use closes its base with, in the order the base declares its generic parameters,
    /// e.g. <c>ShipOrderCommand, bool</c>. The arguments are usually Commands or Queries, so the calling template needs
    /// them as type sources.
    /// </summary>
    public static string GetClosedTypeArguments(ICSharpTemplate template, ClosedUse closedUse)
    {
        return string.Join(", ", closedUse.Arguments.Select(x => template.GetTypeName(x)));
    }

    /// <summary>
    /// The C# type of one of the base request's members, with the base's generic parameters closed by this use's type
    /// arguments (<c>Command : T</c> becomes <c>ShipOrderCommand</c>). Generic parameters are matched by position,
    /// as the designer stores the arguments in the order the base declares its generic types.
    /// </summary>
    public static string GetClosedTypeName(ICSharpTemplate template, ClosedUse closedUse, ITypeReference typeReference)
    {
        var index = closedUse.Base.GenericTypes.ToList().FindIndex(x => x.Id == typeReference.ElementId);
        if (index < 0 || index >= closedUse.Arguments.Count)
        {
            return template.GetTypeName(typeReference)!;
        }

        var name = template.GetTypeName(closedUse.Arguments[index])!;
        name = typeReference.IsNullable ? $"{name}?" : name;
        return typeReference.IsCollection ? $"{template.UseType("System.Collections.Generic.List")}<{name}>" : name;
    }

    /// <summary>
    /// The closed use's response type: its base's response with the base's generic parameters closed by this use's type
    /// arguments (<c>IdentifiedCommand&lt;T, R&gt; : R</c> closed as <c>&lt;ShipOrderCommand, bool&gt;</c> gives
    /// <c>bool</c>), or <c>null</c> when the base returns nothing.
    /// </summary>
    public static string? GetClosedResponseTypeName(ICSharpTemplate template, ClosedUse closedUse)
    {
        var typeReference = closedUse.Base.TypeReference;
        if (typeReference == null || string.IsNullOrEmpty(typeReference.ElementId))
        {
            return null;
        }

        return GetClosedTypeName(template, closedUse, typeReference);
    }

    /// <summary>
    /// The closed use's constructor takes the base request's fields first, typed with the closed arguments, and passes
    /// them to <c>base(...)</c>; its own fields follow as usual.
    /// </summary>
    public static void AddBaseConstructorParameters(ICSharpTemplate template, CSharpConstructor ctor, ClosedUse closedUse)
    {
        var baseFields = closedUse.Base.ChildElements
            .Where(x => x.SpecializationTypeId == DTOFieldModel.SpecializationTypeId)
            .Select(x => new DTOFieldModel(x))
            .ToList();
        foreach (var field in baseFields)
        {
            ctor.AddParameter(GetClosedTypeName(template, closedUse, field.TypeReference), field.Name.ToParameterName());
        }

        ctor.CallsBase(call =>
        {
            foreach (var field in baseFields)
            {
                call.AddArgument(field.Name.ToParameterName());
            }
        });
    }

    /// <summary>
    /// The open handler closed with this use's type arguments, e.g. <c>IdentifiedCommandHandler&lt;ShipOrderCommand, bool&gt;</c>.
    /// </summary>
    public static string GetClosedBaseHandlerName(ICSharpTemplate template, ClosedUse closedUse, string handlerTemplateId)
    {
        return $"{template.GetTypeName(handlerTemplateId, closedUse.Base)}<{GetClosedTypeArguments(template, closedUse)}>";
    }

    private static HashSet<string> GetWrappedRequestGenericTypes(IElement request)
    {
        return request.ChildElements
            .Where(x => x.SpecializationTypeId == DTOFieldModel.SpecializationTypeId)
            .Select(x => x.TypeReference)
            .Where(t => t?.Element?.SpecializationType == GenericTypeSpecializationType && !t.IsCollection)
            .Select(t => t.Element.Name)
            .ToHashSet();
    }
}
