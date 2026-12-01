using System;
using System.Linq;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modelers.Domain.Api;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.TypeResolvers;
using Intent.Modules.Common.Templates;
using Intent.Modules.Common.Types.Api;
using Intent.Modules.Entities.Settings;
using Intent.Modules.Entities.Templates.CollectionWrapper;
using Intent.Modules.Entities.Templates.DomainEntityInterface;
using Intent.Modules.Entities.Templates.DomainEnum;
using Intent.Modules.Modelers.Domain.Settings;
using Intent.RoslynWeaver.Attributes;
using AttributeModel = Intent.Modelers.Domain.Api.AttributeModel;
using OperationModel = Intent.Modelers.Domain.Api.OperationModel;

namespace Intent.Modules.Entities.Templates;

public abstract class DomainEntityStateTemplateBase : CSharpTemplateBase<ClassModel>, ICSharpFileBuilderTemplate
{
    private DomainEntityInterfaceTemplate _interfaceTemplate;
    protected DomainEntityInterfaceTemplate InterfaceTemplate => _interfaceTemplate ??= GetTemplate<DomainEntityInterfaceTemplate>(DomainEntityInterfaceTemplate.TemplateId, Model);
    protected static string IsMerged => "is-merged";
    public CSharpFile CSharpFile { get; set; }

    [IntentManaged(Mode.Ignore, Signature = Mode.Fully)]
    protected DomainEntityStateTemplateBase(string templateId, IOutputTarget outputTarget, ClassModel model) : base(templateId, outputTarget, model)
    {
        SetDefaultCollectionFormatter(CSharpCollectionFormatter.CreateICollection());
        AddTypeSource(templateId);
        AddTypeSource(DomainEnumTemplate.TemplateId);
        AddTypeSource("Domain.ValueObject");
    }

    protected void AddProperties(CSharpClass @class)
    {
        var isBaseClass = Model.ChildClasses.Any();

        foreach (AttributeModel attribute in Model.Attributes)
        {
            AddProperty(
                @class: @class,
                propertyName: attribute.Name,
                typeReference: attribute.TypeReference,
                model: attribute,
                element: attribute.InternalElement,
                isBaseClass: isBaseClass);

            if (ExecutionContext.Settings.GetDomainSettings().CreateEntityInterfaces() &&
                ExecutionContext.Settings.GetDomainSettings().EnsurePrivatePropertySetters() &&
                !GetTypeName(attribute).Equals(InterfaceTemplate.GetTypeName(attribute)))
            {
                AddInterfaceQualifiedProperty(
                    @class: @class,
                    propertyName: attribute.Name,
                    typeReference: attribute.TypeReference,
                    model: attribute);
            }
        }

        foreach (var associationEnd in Model.AssociatedClasses.Where(x => x.IsNavigable))
        {
            AddProperty(
                @class: @class,
                propertyName: associationEnd.Name,
                typeReference: associationEnd,
                model: associationEnd,
                element: associationEnd.InternalAssociationEnd,
                isBaseClass: isBaseClass);

            if (ExecutionContext.Settings.GetDomainSettings().CreateEntityInterfaces() &&
                !GetTypeName(associationEnd).Equals(InterfaceTemplate.GetTypeName(associationEnd)))
            {
                AddInterfaceQualifiedProperty(
                    @class: @class,
                    propertyName: associationEnd.Name,
                    typeReference: associationEnd,
                    model: associationEnd);
            }
        }
    }

    protected void AddProperty<TModel>(CSharpClass @class, string propertyName, ITypeReference typeReference, TModel model, IElement element, bool isBaseClass)
        where TModel : IMetadataModel, IHasName
    {
        var isPrivateSetterCollection = typeReference.IsCollection &&
                                            ExecutionContext.Settings.GetDomainSettings().EnsurePrivatePropertySetters();
        var propertyType = isPrivateSetterCollection
            ? GetTypeName(typeReference, UseType("System.Collections.Generic.IReadOnlyCollection<{0}>"))
            : typeReference.IsCollection && typeReference.IsPrimitiveType()
                ? GetTypeName(typeReference, UseType("System.Collections.Generic.IList<{0}>"))
                : GetTypeName(typeReference);

        @class.AddProperty(propertyType, model, property =>
        {
            var metadatamodel = model as IMetadataModel;

            property.TryAddXmlDocComments(element);
            property.AddMetadata("model", metadatamodel);

            if (isPrivateSetterCollection)
            {
                var fieldName = propertyName.ToPrivateMemberName();
                @class.AddField(AsListType(), fieldName, field =>
                {
                    field.AddMetadata("model", metadatamodel);
                    field.WithInstantiation();
                });

                property.Getter
                    .WithExpressionImplementation($"{fieldName}.AsReadOnly()");

                property.Setter
                    .WithExpressionImplementation($"{fieldName} = new {AsListType()}(value)")
                    .Private()
                    ;

                return;
            }

            if (ExecutionContext.Settings.GetDomainSettings().EnsurePrivatePropertySetters())
            {
                if (isBaseClass)
                {
                    property.ProtectedSetter();
                }
                else
                {
                    property.PrivateSetter();
                }
            }

            if (metadatamodel is AttributeModel attribute && !string.IsNullOrWhiteSpace(attribute.Value))
            {
                property.WithInitialValue(attribute.Value.AsFormattedValidTypeValue(this, typeReference));
            }
            else if (metadatamodel is AssociationEndModel associationEnd && !string.IsNullOrWhiteSpace(associationEnd.Value))
            {
                property.WithInitialValue(associationEnd.Value);
            }
            else if (typeReference.IsCollection)
            {
                property.WithInstantiation();
            }

            return;

            string AsListType()
            {
                return GetTypeName(typeReference, UseType("System.Collections.Generic.List<{0}>")).Replace("?", "");
            }
        });
    }

    protected void AddInterfaceQualifiedProperty(CSharpClass @class, string propertyName, ITypeReference typeReference, IMetadataModel model)
    {
        @class.AddProperty($"{InterfaceTemplate.GetTypeName(typeReference)}", $"{propertyName.ToPascalCase()}", property =>
        {
            property.ExplicitlyImplements(this.GetDomainEntityInterfaceName());
            property.AddMetadata("model", model);

            if (ExecutionContext.Settings.GetDomainSettings().EnsurePrivatePropertySetters())
            {
                property.ReadOnly();
            }
            else
            {
                property.Setter.WithExpressionImplementation($"{propertyName.ToPascalCase()} = {CastArgumentIfNecessary(typeReference, "value")}");
            }

            property.WithoutAccessModifier();
            property.Getter.WithExpressionImplementation(typeReference.IsCollection && !ExecutionContext.Settings.GetDomainSettings().EnsurePrivatePropertySetters()
                ? $"{propertyName.ToPascalCase()}.{UseStaticMethod(CollectionWrapperTemplate.TemplateId, "CreateWrapper")}<{InterfaceTemplate.GetTypeName((IElement)typeReference.Element)}, {GetTypeName((IElement)typeReference.Element)}>()"
                : $"{propertyName.ToPascalCase()}");
        });
    }

    protected void AddInterfaceQualifiedMethod(CSharpClass @class, OperationModel operation)
    {
        @class.AddMethod(InterfaceTemplate.GetOperationReturnType(operation),
            $"{this.GetDomainEntityInterfaceName()}.{operation.Name}", method =>
            {
                if (@class.TryGetMetadata<bool>(IsMerged, out var isMerged) && isMerged)
                {
                    method.AddAttribute($"IntentManaged(Mode.Fully)");
                }
                method.WithoutAccessModifier();
                foreach (var parameter in operation.Parameters)
                {
                    method.AddParameter(InterfaceTemplate.GetOperationTypeName(parameter), parameter.Name.ToParameterName(),
                        parm => parm.WithDefaultValue(parameter.Value));
                }

                // The forwarded call is a hand-built string, so it must use the same name as the declaration above:
                // ToParameterName also escapes keywords (e.g. "object" -> "@object").
                var join = string.Join(", ", operation.Parameters.Select(x => $"{CastArgumentIfNecessary(x.TypeReference, x.Name.ToParameterName())}"));

                method.AddStatement(
                    $"{(operation.ReturnType != null ? "return " : string.Empty)}{operation.Name}({join});");
            });
    }

    protected string GetOperationReturnType(OperationModel o)
    {
        if (o.TypeReference.Element == null)
        {
            return o.IsAsync() ? "Task" : "void";
        }
        return o.IsAsync() ? $"Task<{GetTypeName(o.TypeReference, "System.Collections.Generic.IEnumerable<{0}>")}>" : GetTypeName(o.TypeReference, "System.Collections.Generic.IEnumerable<{0}>");
    }

    protected string GetOperationTypeName(IHasTypeReference hasTypeReference)
    {
        return GetOperationTypeName(hasTypeReference.TypeReference);
    }

    protected string GetOperationTypeName(ITypeReference type)
    {
        return GetTypeName(type, "System.Collections.Generic.IEnumerable<{0}>"); // fall back on normal type resolution.
    }

    private string UseStaticMethod(string templateIdOrRole, string methodName)
    {
        AddUsing(GetTemplate<ICSharpTemplate>(templateIdOrRole).Namespace);
        return methodName;
    }

    private string CastArgumentIfNecessary(ITypeReference typeReference, string argumentName)
    {
        var interfaceType = InterfaceTemplate.GetTypeInfo(typeReference);
        if (!string.Equals(interfaceType.ToString(), GetTypeInfo(typeReference).ToString()))
        {
            if (interfaceType.IsCollection)
            {
                return $"{argumentName}.{UseType("System.Linq.Cast")}<{GetTypeName(typeReference, collectionFormat: "{0}")}>().ToList()";
            }

            return $"({GetTypeName(typeReference)}) {argumentName}";
        }

        return argumentName;
    }

    //private string FormatInitialValue(string value, ITypeReference typeReference)
    //{
    //    var element = typeReference.Element;

    //    if (element.IsEnumModel() && !value.Contains('.') && element.AsEnumModel().Literals.Any(l => l.Name == value))
    //    {
    //        return $"{GetTypeName(typeReference)}.{value}";
    //    }

    //    // String: wrap in quotes unless it is already quoted, is null/default, or looks like a method call / field reference
    //    if (element != null && element.IsStringType()
    //        && !value.StartsWith('"')
    //        && !value.StartsWith('@')
    //        && value != "null"
    //        && value != "default"
    //        && !value.Contains('(')
    //        && !value.Contains('.'))
    //    {
    //        return $"\"{value}\"";
    //    }

    //    return value;
    //}
}