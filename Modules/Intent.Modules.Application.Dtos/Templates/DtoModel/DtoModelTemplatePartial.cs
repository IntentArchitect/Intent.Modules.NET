using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Threading;
using Intent.CodeToModelOperations;
using Intent.Engine;
using Intent.Exceptions;
using Intent.Metadata.Models;
using Intent.Modelers.Services.Api;
using Intent.Modules.Application.Dtos.Settings;
using Intent.Modules.Application.Dtos.Templates.ContractEnumModel;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.CodeToModelSynchronization;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.TypeResolvers;
using Intent.Modules.Common.Templates;
using Intent.Modules.Common.TypeResolution;
using Intent.Modules.Common.Types.Api;
using Intent.Modules.Common.VisualStudio;
using Intent.Modules.Constants;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;
using static Intent.Modules.Constants.TemplateRoles.Blazor.Client;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Application.Dtos.Templates.DtoModel
{
    [IntentManaged(Mode.Merge)]
    public partial class DtoModelTemplate : CSharpTemplateBase<DTOModel, DtoModelDecorator>, ICSharpFileBuilderTemplate, ISynchronizeCSharpCodeToModel
    {
        public const string TemplateId = "Intent.Application.Dtos.DtoModel";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public DtoModelTemplate(IOutputTarget outputTarget, DTOModel model) : base(TemplateId, outputTarget, model)
        {
            FulfillsRole(TemplateRoles.Application.Contracts.Dto);
            AddAssemblyReference(new GacAssemblyReference("System.Runtime.Serialization"));
            SetDefaultCollectionFormatter(CSharpCollectionFormatter.CreateList());
            AddTypeSource(DtoModelTemplate.TemplateId);
            AddTypeSource(TemplateRoles.Domain.Enum);
            AddTypeSource(TemplateRoles.Domain.DataContract);
            AddTypeSource(TemplateRoles.Application.Contracts.Enum);
            AddTypeSource(TemplateRoles.Application.Contracts.Clients.Enum);
            AddTypeSource(ContractEnumModelTemplate.TemplateId);

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                throw new ElementException(model.InternalElement, "DTO model name cannot be empty.");
            }

            var csharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath());
            AddTypeDeclaration(csharpFile);
            csharpFile.OnBuild((Action<CSharpFile>)(file =>
            {
                var @class = file.TypeDeclarations.First();
                @class.RepresentsModel(Model);

                ConfigureClass(@class);

                var enterClass = GetDecorators(d => d.EnterClass());
                foreach (var line in enterClass)
                    @class.AddCodeBlock(line);

                // See this article on how to handle NRTs for DTOs
                // https://github.com/dotnet/docs/issues/18099
                @class.AddConstructor();
                var ctor = @class.Constructors.First();
                if (IsNonPublicPropertyAccessors())
                {
                    // if there are no fields, and the second constructor is added
                    // there are conflicts
                    if (GetFieldsHierarchally(Model).Any())
                    {
                        @class.AddConstructor(protectedCtor =>
                        {
                            if (ExecutionContext.Settings.GetDTOSettings().Sealed())
                            {
                                protectedCtor.Private();
                            }
                            else
                            {
                                protectedCtor.Protected();
                            }
                            PopulateDefaultCtor(protectedCtor);
                        });

                        var dtoFields = GetFieldsHierarchally(Model);
                        // get the last property which has no value. All items occuring before this cannot have a default value set in the constructor
                        var lastNonNullable = dtoFields
                            .Select((p, i) => new { Item = p, Index = i })
                            .Where(x => string.IsNullOrEmpty(x.Item.Value))
                            .Select(x => x.Index)
                            .LastOrDefault(0);

                        List<string> nulledFields = [];
                        foreach (var field in dtoFields)
                        {
                            // should the default value be set, based on the position of it as a argument
                            var setDefaultValue = ShouldSetDefaultValue(lastNonNullable, field);
                            // set the type
                            var typeValue = GetTypeReferenceName(field, setDefaultValue);

                            ctor.AddParameter(typeValue, field.Name.ToParameterName(), param =>
                            {
                                // only parameters with a value AFTER the last parameter with a value get the value specified
                                if (setDefaultValue)
                                {
                                    param.WithDefaultValue(field.Value.AsFormattedValidTypeValue(this, field.TypeReference));

                                    // if is a collection, with a default value, set to null instead
                                    // and store the fieldId
                                    if (field.TypeReference?.IsCollection ?? false)
                                    {
                                        param.WithDefaultValue("null");
                                        nulledFields.Add(field.Id);
                                    }
                                }
                            });
                        }

                        foreach (var field in Model.Fields)
                        {
                            var assignmentStatement = !nulledFields.Contains(field.Id) ?
                                field.Name.ToParameterName() :
                                $"{field.Name.ToParameterName()} ?? {field.Value}";

                            ctor.AddStatement($"{field.Name.ToPascalCase()} = {assignmentStatement};");
                        }

                        var inheritedFields = GetInheritedFields(Model);
                        if (inheritedFields.Any())
                        {
                            ctor.CallsBase(c =>
                            {
                                foreach (var x in inheritedFields)
                                {
                                    c.AddArgument(x.Name.ToParameterName());
                                }
                            });
                        }
                    }
                }
                else
                {
                    PopulateDefaultCtor(ctor);
                }

                if (!Model.IsAbstract && ExecutionContext.Settings.GetDTOSettings().StaticFactoryMethod())
                {
                    var genericTypes = Model.GenericTypes.Any()
                        ? $"<{string.Join(", ", model.GenericTypes)}>"
                        : string.Empty;
                    @class.AddMethod($"{base.GetTypeName(this)}{genericTypes}", "Create", method =>
                    {
                        method.Static();

                        var dtoFields = GetFieldsHierarchally(Model);
                        // get the last property which has no value. All items occuring before this cannot have a default value set in the constructor
                        var lastNonNullable = dtoFields
                            .Select((p, i) => new { Item = p, Index = i })
                            .Where(x => string.IsNullOrEmpty(x.Item.Value))
                            .Select(x => x.Index)
                            .LastOrDefault(0);

                        // keeps track of any (collection) fields which have been set to null instead of the default value specified
                        List<string> nulledFields = [];
                        foreach (var field in dtoFields)
                        {
                            bool setDefaultValue = ShouldSetDefaultValue(lastNonNullable, field);
                            string typeValue = GetTypeReferenceName(field, setDefaultValue);

                            method.AddParameter(typeValue, field.Name.ToParameterName(), param =>
                            {
                                // only parameters with a value AFTER the last parameter with a value get the value specified
                                if (setDefaultValue)
                                {
                                    param.WithDefaultValue(field.Value.AsFormattedValidTypeValue(this, field.TypeReference));

                                    // if is a collection, with a default value, set to null instead
                                    // and store the fieldId
                                    if (field.TypeReference?.IsCollection ?? false)
                                    {
                                        param.WithDefaultValue("null");
                                        nulledFields.Add(field.Id);
                                    }
                                }
                            });
                        }

                        if (IsNonPublicPropertyAccessors())
                        {
                            method.AddInvocationStatement($"return new {base.GetTypeName(this)}{genericTypes}", block =>
                            {
                                foreach (var field in GetFieldsHierarchally(Model))
                                {
                                    block.AddArgument(field.Name.ToParameterName());
                                }
                            });
                        }
                        else
                        {
                            method.AddObjectInitializerBlock($"return new {base.GetTypeName(this)}{genericTypes}", block =>
                            {
                                foreach (var field in GetFieldsHierarchally(Model))
                                {
                                    var assignmentStatement = !nulledFields.Contains(field.Id) ?
                                        new CSharpStatement(field.Name.ToParameterName()) :
                                        new CSharpStatement($"{field.Name.ToParameterName()} ?? {field.Value}");

                                    block.AddInitStatement(field.Name.ToPascalCase(), assignmentStatement);
                                }
                                block.WithSemicolon();
                            });
                        }
                    });
                }

                foreach (var field in Model.Fields)
                {
                    @class.AddProperty(base.GetTypeName(field.TypeReference), field.Name.ToPascalCase(), property =>
                    {
                        property.RepresentsModel(field);
                        property.TryAddXmlDocComments(field.InternalElement);
                        SetAccessLevel(property.Setter);
                        property.WithComments(field.GetXmlDocLines());
                        property.AddMetadata("model", field);
                        AddPropertyAttributes(property, field);
                        if (!string.IsNullOrWhiteSpace(field.Value))
                        {
                            property.WithInitialValue(field.Value.AsFormattedValidTypeValue(this, field.TypeReference));

                            var defaultValueKind = GetDefaultValueAttributeKind(field);
                            if (defaultValueKind != DefaultValueAttributeKind.None)
                            {
                                property.AddAttribute(UseType("System.ComponentModel.DefaultValue"), attribute =>
                                {
                                    if (defaultValueKind == DefaultValueAttributeKind.TypeAndString)
                                    {
                                        attribute.AddArgument($"typeof({GetTypeName(field.TypeReference)})");
                                        attribute.AddArgument($"\"{field.Value.AsFormattedValidTypeValue(this, field.TypeReference)}\"");
                                    }
                                    else
                                    {
                                        attribute.AddArgument(field.Value.AsFormattedValidTypeValue(this, field.TypeReference));
                                    }
                                });
                            }
                        }

                        if (field.HasStereotype("OpenAPI Settings")
                            && !string.IsNullOrWhiteSpace(field.GetStereotype("OpenAPI Settings").GetProperty("Example Value")?.Value))
                        {
                            property.WithComments(xmlComments: $"/// <example>{field.GetStereotype("OpenAPI Settings").GetProperty("Example Value")?.Value}</example>");
                        }
                    });
                }

                var exitClass = GetDecorators(d => d.ExitClass());
                foreach (var line in exitClass)
                    @class.AddCodeBlock(line);
            }));
            CSharpFile = csharpFile;
        }

        private string GetTypeReferenceName(DTOFieldModel field, bool setDefaultValue)
        {
            // set the type
            var typeValue = GetTypeName(field.TypeReference);

            // if we are setting the default value, and the type is a collection, we need to make it nullable in order to set the default value to null
            if (setDefaultValue && (field.TypeReference?.IsCollection ?? false) && (!field.TypeReference?.IsNullable ?? false))
            {
                typeValue = $"{GetTypeName(field.TypeReference)}?";
            }

            return typeValue;
        }

        private static bool ShouldSetDefaultValue(int lastNonNullable, DTOFieldModel field)
        {
            // should the default value be set, based on the position of it as a argument
            return field.InternalElement.Order >= lastNonNullable && !string.IsNullOrEmpty(field.Value);
        }

        private IEnumerable<DTOFieldModel> GetFieldsHierarchally(DTOModel model)
        {
            if (model.ParentDtoTypeReference?.Element.IsDTOModel() == true)
            {
                return GetFieldsHierarchally(model.ParentDtoTypeReference.Element.AsDTOModel()).Concat(model.Fields);
            }
            return model.Fields;
        }

        private IEnumerable<DTOFieldModel> GetInheritedFields(DTOModel model, bool first = true)
        {
            if (model.ParentDtoTypeReference?.Element.IsDTOModel() == true)
            {
                return GetInheritedFields(model.ParentDtoTypeReference.Element.AsDTOModel(), false);
            }
            if (!first)
            {
                return model.Fields;
            }
            else
            {
                return new List<DTOFieldModel>();
            }
        }


        private bool IsNonPublicPropertyAccessors()
        {
            var setting = ExecutionContext.Settings.GetDTOSettings().PropertySetterAccessibility().AsEnum();
            return setting switch
            {
                DTOSettings.PropertySetterAccessibilityOptionsEnum.Init => false,
                DTOSettings.PropertySetterAccessibilityOptionsEnum.Internal => true,
                DTOSettings.PropertySetterAccessibilityOptionsEnum.Private => true,
                DTOSettings.PropertySetterAccessibilityOptionsEnum.Protected => true,
                DTOSettings.PropertySetterAccessibilityOptionsEnum.Public => false,
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        private void PopulateDefaultCtor(CSharpConstructor ctor)
        {
            foreach (var field in Model.Fields)
            {
                if (string.IsNullOrWhiteSpace(field.Value))
                {
                    var typeInfo = GetTypeInfo(field.TypeReference);
                    if (NeedsNullabilityAssignment(typeInfo))
                    {
                        ctor.AddStatement($"{field.Name.ToPascalCase()} = null!;");
                    }
                }
            }
        }

        private static DefaultValueAttributeKind GetDefaultValueAttributeKind(DTOFieldModel field)
        {
            if (field.TypeReference?.IsCollection == true) return DefaultValueAttributeKind.None;
            var element = field.TypeReference?.Element;
            if (element == null) return DefaultValueAttributeKind.None;

            if (element.IsEnumModel() ||
                element.IsStringType() ||
                element.IsBoolType() ||
                element.IsCharType() ||
                element.IsIntType() ||
                element.IsLongType() ||
                element.IsFloatType() ||
                element.IsDoubleType() ||
                element.IsDecimalType())
                return DefaultValueAttributeKind.Simple;

            if (element.IsDateType() ||
                element.IsDateTimeType() ||
                element.IsDateTimeOffsetType() ||
                element.IsGuidType())
                return DefaultValueAttributeKind.TypeAndString;

            return DefaultValueAttributeKind.None;
        }

        private enum DefaultValueAttributeKind
        {
            None,
            Simple,
            TypeAndString
        }

        private bool NeedsNullabilityAssignment(IResolvedTypeInfo typeInfo)
        {
            return !(typeInfo.IsPrimitive
                || typeInfo.IsNullable == true
                || (typeInfo.TypeReference != null && typeInfo.TypeReference.Element.IsEnumModel())
                || (Model.GenericTypes.Any(x => typeInfo.Name == x)));
        }

        private void SetAccessLevel(CSharpPropertyAccessor setter)
        {
            var setting = ExecutionContext.Settings.GetDTOSettings().PropertySetterAccessibility().AsEnum();
            switch (setting)
            {
                case DTOSettings.PropertySetterAccessibilityOptionsEnum.Init:
                    setter.Init();
                    break;
                case DTOSettings.PropertySetterAccessibilityOptionsEnum.Internal:
                    setter.Internal();
                    break;
                case DTOSettings.PropertySetterAccessibilityOptionsEnum.Private:
                    setter.Private();
                    break;
                case DTOSettings.PropertySetterAccessibilityOptionsEnum.Protected:
                    setter.Protected();
                    break;
                case DTOSettings.PropertySetterAccessibilityOptionsEnum.Public:
                default:
                    //This property is public so don't want to duplicate the accessor
                    //setter.Public();
                    break;
            }
        }

        private void AddTypeDeclaration(CSharpFile csharpFile)
        {
            var typeDeclarationSetting = ExecutionContext.Settings.GetDTOSettings().Type();
            if (typeDeclarationSetting.IsRecord())
            {
                csharpFile.AddRecord($"{Model.Name}");
            }
            else
            {
                csharpFile.AddClass($"{Model.Name}");
            }
        }

        private void AddPropertyAttributes(CSharpProperty property, DTOFieldModel field)
        {
            var attributes = GetDecorators(x => x.PropertyAttributes(Model, field));
            foreach (var attribute in attributes)
                property.AddAttribute(attribute);
            if (TryGetSerializedName(field, out var serializedName))
            {
                property.AddAttribute(UseType("System.Text.Json.Serialization.JsonPropertyName"), attribute =>
                {
                    attribute.AddArgument($"\"{serializedName}\"");
                });
            }
        }

        private bool TryGetSerializedName(DTOFieldModel field, out string serializedName)
        {
            if (field.HasStereotype("Serialization Settings"))
            {
                var serializationSettings = field.GetStereotype("Serialization Settings");
                var namingConvention = serializationSettings.GetProperty<string>("Naming Convention");
                serializedName = namingConvention == "Custom"
                    ? serializationSettings.GetProperty<string>("Custom Name")
                    : ApplyConvention(field.Name, namingConvention);
                return true;
            }

            if (Model.HasStereotype("Serialization Settings"))
            {
                var namingConvention = Model.GetStereotype("Serialization Settings").GetProperty<string>("Field Naming Convention");
                serializedName = ApplyConvention(field.Name, namingConvention);
                return true;
            }

            serializedName = null;
            return false;
        }

        private static string ApplyConvention(string name, string convention)
        {
            return convention switch
            {
                "Camel Case" => name.ToCamelCase(),
                "Pascal Case" => name.ToPascalCase(),
                "Snake Case" => name.ToSnakeCase(),
                "Kebab Case" => name.ToKebabCase(),
                _ => throw new ArgumentOutOfRangeException(nameof(convention), $"{convention} is not a valid casing convention"),
            };
        }

        private void ConfigureClass(CSharpClass @class)
        {
            bool isTypeSealed = ExecutionContext.Settings.GetDTOSettings().Sealed();
            @class.AddMetadata("model", Model);
            if (Model.IsAbstract)
            {
                @class.Abstract();
            }
            if (isTypeSealed)
            {
                @class.Sealed();
            }
            @class.TryAddXmlDocComments(Model.InternalElement);
            if (Model.GenericTypes.Any())
            {
                foreach (var genericType in Model.GenericTypes)
                {
                    @class.AddGenericParameter(genericType);
                }
            }
            if (Model.ParentDtoTypeReference != null)
            {
                @class.WithBaseType(GetTypeName(Model.ParentDtoTypeReference));
                if (isTypeSealed)
                {
                    if (TryGetTemplate<ICSharpFileBuilderTemplate>(TemplateRoles.Application.Contracts.Dto, Model.ParentDtoTypeReference.Element, out var template))
                    {
                        var parentClass = template.CSharpFile.TypeDeclarations.First();
                        parentClass.Unsealed();
                    }
                }
            }
            else if (GetDecorators().Any(x => !string.IsNullOrWhiteSpace(x.BaseClass())))
            {
                @class.WithBaseType(GetDecorators().FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.BaseClass()))?.BaseClass());
            }

            @class.ImplementsInterfaces(GetDecorators().SelectMany(x => x.BaseInterfaces()));

            @class.XmlComments.AddStatements(Model.GetXmlDocLines());

            var attributes = GetDecorators(x => x.ClassAttributes(Model));
            foreach (var attr in attributes)
            {
                @class.AddAttribute(attr);
            }
        }

        private List<string> GetDecorators(Func<DtoModelDecorator, string> decoratorAction)
        {
            return GetDecorators()
                .Select(x => decoratorAction(x))
                .Where(x => x != null && x.Trim() != string.Empty)
                .ToList();
        }

        [IntentManaged(Mode.Fully)]
        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Ignore)]
        protected override CSharpFileConfig DefineFileConfig()
        {

            return new CSharpFileConfig(
                className: Model.Name,
                @namespace: $"{this.GetNamespace()}",
                fileName: $"{GetTemplateFileName()}",
                relativeLocation: $"{this.GetFolderPath()}");
        }

        [IntentManaged(Mode.Fully)]
        public override string TransformText()
        {
            return CSharpFile.ToString();
        }

#pragma warning disable IDE0010
        private string GetTemplateFileName()
        {
            if (!Model.GenericTypes.Any())
            {
                return Model.Name;
            }

            return $"{Model.Name}Of{string.Join("And", Model.GenericTypes)}";
        }

        public IReadOnlyCollection<ICodeToModelOperation> GetCodeToOperationModels()
        {
            var properties = _rootComparisonNode?
                .ChildNodes.FirstOrDefault(x => x.SyntaxKind == CSharpSyntaxKind.NamespaceDeclaration)?
                .ChildNodes.FirstOrDefault(x => x.SyntaxKind == CSharpSyntaxKind.ClassDeclaration)?
                .ChildNodes.Where(x => x.SyntaxKind == CSharpSyntaxKind.PropertyDeclaration)
                    .ToArray();

            if (properties == null || properties.Length == 0)
            {
                return [];
            }

            var changes = new List<ICodeToModelOperation>();

            foreach (var property in properties)
            {
                var typeReference = TryGetTypeReference((property.Current ?? property.Generated)!.TypeName!, Model.InternalElement.Package, out var reference)
                    ? CodeToModelOperationFactory.Instance.TypeReference(reference)
                    : null;

                switch (property.DifferenceType)
                {
                    case CSharpDifferenceType.Added:
                        changes.Add(CodeToModelOperationFactory.Instance.CreateChildElement(
                            parent: Model.InternalElement,
                            newElementId: Guid.NewGuid().ToString(),
                            name: property.Current!.Identifier!,
                            specialization: DTOFieldModel.SpecializationType,
                            specializationId: DTOFieldModel.SpecializationTypeId,
                            typeReference: typeReference));
                        break;
                    case CSharpDifferenceType.Changed:
                        var fieldToUpdate = Model.Fields.FirstOrDefault(x => string.Equals(x.Name, property.Generated!.Identifier, StringComparison.OrdinalIgnoreCase));
                        if (fieldToUpdate != null)
                        {
                            changes.Add(CodeToModelOperationFactory.Instance.UpdateElement(
                                element: fieldToUpdate.InternalElement,
                                name: property.Current!.Identifier.ToPascalCase(),
                                typeReference: typeReference));
                        }

                        break;
                    case CSharpDifferenceType.Removed:
                        var fieldToRemove = Model.Fields.FirstOrDefault(x => string.Equals(x.Name, property.Generated!.Identifier, StringComparison.OrdinalIgnoreCase));
                        if (fieldToRemove != null)
                        {
                            changes.Add(CodeToModelOperationFactory.Instance.DeleteElement(fieldToRemove.InternalElement));
                        }

                        break;
                }
            }

            return changes;
        }
#pragma warning restore IDE0010

        private ICSharpSemanticComparisonNode _rootComparisonNode;

        public void Accept(ICSharpSemanticComparisonNode rootComparisonNode)
        {
            _rootComparisonNode = rootComparisonNode;
        }
    }
}
