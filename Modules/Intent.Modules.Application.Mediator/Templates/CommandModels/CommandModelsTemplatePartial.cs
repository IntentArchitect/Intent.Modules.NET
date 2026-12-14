using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Modelers.Services.CQRS.Api;
using Intent.Modules.Application.Cqrs.Shared;
using Intent.Modules.Application.Mediator.Templates.CommandHandler;
using Intent.Modules.Application.Mediator.Templates.CommandHandlerSkill;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.TypeResolvers;
using Intent.Modules.Common.Templates;
using Intent.Modules.Constants;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Application.Mediator.Templates.CommandModels
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class CommandModelsTemplate : CSharpTemplateBase<CommandModel>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.Application.Mediator.CommandModels";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public CommandModelsTemplate(IOutputTarget outputTarget, CommandModel model) : base(TemplateId, outputTarget, model)
        {
            AddNugetDependency(NugetPackages.MediatorAbstractions(outputTarget));

            FulfillsRole("Application.Contract.Command");

            SetDefaultCollectionFormatter(CSharpCollectionFormatter.CreateList());
            AddTypeSource("Domain.Enum");
            AddTypeSource("Domain.DataContract");
            AddTypeSource("Application.Contract.Dto");
            AddTypeSource("Application.Contract.Enum");
            AddTypeSource(TemplateRoles.Application.Contracts.Clients.Dto);
            AddTypeSource(TemplateRoles.Application.Contracts.Clients.Enum);

            var closedUse = CqrsGenericRequestHelpers.GetClosedUse(model.InternalElement);
            if (closedUse != null)
            {
                // The base request and its type arguments are Commands or Queries
                AddTypeSource(TemplateId);
                AddTypeSource(QueryModels.QueryModelsTemplate.TemplateId);
            }

            CSharpFile = new CSharpFile(this.GetCqrsNamespace(), this.GetCqrsFolderPath())
                .AddUsing("System")
                .AddClass(Model.Name, @class =>
                {
                    @class.RepresentsModel(model);
                    @class.TryAddXmlDocComments(Model.InternalElement);
                    CqrsModelTemplateHelpers.AddAuthorization(this, @class, Model.InternalElement, "Command");
                    if (Model.InternalElement.IsAbstract)
                    {
                        @class.Abstract();
                    }

                    if (closedUse != null)
                    {
                        // A closed use subclasses its generic base, and is the type the source generator routes
                        @class.WithBaseType(GetTypeName(closedUse.BaseTypeReference));
                    }

                    // A generic Command carries no Mediator interface: the source generator would register its pipeline
                    // behaviours for the open type, which doesn't compile (see CONTEXT.md). Its closed uses carry it.
                    CqrsGenericRequestHelpers.AddGenericParameters(this, @class, Model.InternalElement, CqrsGenericConstraintRules.Mediator);
                    if (!Model.InternalElement.GenericTypes.Any())
                    {
                        var responseType = CqrsGenericRequestHelpers.GetResponseTypeName(this, Model.InternalElement);
                        @class.ImplementsInterface(responseType != null
                            ? $"{UseType("Mediator.ICommand")}<{responseType}>"
                            : UseType("Mediator.ICommand"));
                    }

                    @class.AddConstructor();
                    var ctor = @class.Constructors.First();
                    if (closedUse != null)
                    {
                        CqrsGenericRequestHelpers.AddBaseConstructorParameters(this, ctor, closedUse);
                    }

                    // get the last property which has no value. All items occurring before this cannot have a default value set in the constructor
                    var lastNonNullable = Model.Properties.LastOrDefault(p => string.IsNullOrEmpty(p.Value))?.InternalElement.Order ?? 0;

                    List<string> nulledFields = [];
                    foreach (var property in Model.Properties)
                    {
                        // should the default value be set, based on the position of it as an argument
                        var setDefaultValue = property.ShouldSetDefaultValue(lastNonNullable);
                        // set the type
                        var typeValue = property.GetTypeReferenceName(setDefaultValue, this);

                        ctor.AddParameter(typeValue, property.Name.ToParameterName(), param =>
                        {
                            param.AddMetadata("model", property);

                            // only parameters with a value AFTER the last parameter with a value get the value specified
                            if (setDefaultValue)
                            {
                                param.WithDefaultValue(property.Value.AsFormattedValidTypeValue(this, property.TypeReference));

                                // if is a collection, with a default value, set to null instead
                                if (property.TypeReference?.IsCollection ?? false)
                                {
                                    param.WithDefaultValue("null");
                                    nulledFields.Add(property.Id);
                                }
                            }

                            // AddProperty is used instead of IntroduceProperty as the property and the parameter might not have the same type
                            // One could be non-nullable and the other not, specifically when its a collection with default value
                            @class.AddProperty(GetTypeName(property), property.Name.ToPropertyName(), prop =>
                            {
                                prop.AddMetadata("model", property);
                                prop.TryAddXmlDocComments(property.InternalElement);
                                prop.RepresentsModel(property);

                                var defaultValueKind = property.GetDefaultValueAttributeKind();
                                if (!string.IsNullOrWhiteSpace(property.Value) && defaultValueKind != DefaultValueAttributeKind.None)
                                {
                                    prop.AddAttribute(UseType("System.ComponentModel.DefaultValue"), attribute =>
                                    {
                                        if (defaultValueKind == DefaultValueAttributeKind.TypeAndString)
                                        {
                                            attribute.AddArgument($"typeof({GetTypeName(property.TypeReference)})");
                                            attribute.AddArgument($"\"{property.Value.AsFormattedValidTypeValue(this, property.TypeReference)}\"");
                                        }
                                        else
                                        {
                                            attribute.AddArgument(property.Value.AsFormattedValidTypeValue(this, property.TypeReference));
                                        }
                                    });
                                }

                                if (property.HasStereotype("OpenAPI Settings")
                                    && !string.IsNullOrWhiteSpace(property.GetStereotype("OpenAPI Settings").GetProperty("Example Value")?.Value))
                                {
                                    prop.WithComments(xmlComments: $"/// <example>{property.GetStereotype("OpenAPI Settings").GetProperty("Example Value")?.Value}</example>");
                                }

                                // Do the assignment in the constructor, if the parameter has a default value, we need to use the null-coalescing operator to assign the default value to the property if the parameter is null
                                var rhs = setDefaultValue && nulledFields.Contains(property.Id) ? $"{property.Name.ToParameterName()} ?? {property.Value}" :
                                    property.Name.ToParameterName();
                                var assignmentStatement = new CSharpFieldAssignmentStatement(prop.Name, rhs);
                                ctor.AddStatement(assignmentStatement);
                            });
                        });
                    }
                });

            // The handler template still registers (its type name resolves here), but it does not run.
            if (ExecutionContext.ConsolidateIntoSingleFile())
            {
                FulfillsRole(TemplateRoles.Application.Handler.Command);
                FulfillsRole(TemplateRoles.Application.Validation.Command);
                CommandHandlerTemplate.Configure(this);
            }
        }

        [IntentManaged(Mode.Fully)]
        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Ignore)]
        protected override CSharpFileConfig DefineFileConfig()
        {
            return ExecutionContext.ConsolidateIntoSingleFile()
                ? CSharpFile.GetConfig()
                    .WithAISummary("Mediator command " + Model.Name + " with its handler implementation.")
                    .WithAIContext(
                        $"""
                        Use the `{CommandHandlerSkillTemplate.SkillName}` skill when modifying the handler in this file.
                        """)
                : CSharpFile.GetConfig();
        }

        [IntentManaged(Mode.Fully)]
        public override string TransformText()
        {
            return CSharpFile.ToString();
        }
    }
}