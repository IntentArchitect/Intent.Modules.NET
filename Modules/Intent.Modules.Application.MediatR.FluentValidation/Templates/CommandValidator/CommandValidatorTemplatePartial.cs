using System;
using System.Collections.Generic;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modelers.Services.Api;
using Intent.Modelers.Services.CQRS.Api;
using Intent.Modules.Application.Cqrs.Shared;
using Intent.Modules.Application.FluentValidation.Settings;
using Intent.Modules.Application.MediatR.Settings;
using Intent.Modules.Application.MediatR.Templates.CommandModels;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Constants;
using Intent.Modules.FluentValidation.Shared;
using Intent.Modules.FluentValidation.Shared.Templates.DtoValidator;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: DefaultIntentManaged(Mode.Ignore, Targets = Targets.Usings)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Application.MediatR.FluentValidation.Templates.CommandValidator
{
    [IntentManaged(Mode.Ignore)]
    public class CommandValidatorTemplate : DtoValidatorTemplateBase
    {
        [IntentManaged(Mode.Fully)]
        public const string TemplateId = "Intent.Application.MediatR.FluentValidation.CommandValidator";

        [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
        public CommandValidatorTemplate(IOutputTarget outputTarget, CommandModel model, IEnumerable<IAssociationEnd> associationedElements)
            : base(
                templateId: TemplateId,
                outputTarget: outputTarget,
                model: new DTOModel(model.InternalElement),
                toValidateTemplateId: CommandModelsTemplate.TemplateId,
                dtoTemplateId: TemplateRoles.Application.Contracts.Dto,
                dtoValidatorTemplateId: TemplateRoles.Application.Validation.Dto,
                modelParameterName: "command",
                validatorProviderInterfaceTemplateId: "Application.Common.ValidatorProviderInterface",
                uniqueConstraintValidationEnabled: outputTarget.ExecutionContext.Settings.GetFluentValidationApplicationLayer().UniqueConstraintValidation().IsDefaultEnabled(),
                repositoryInjectionEnabled: true,
                customValidationEnabled: true,
                sourceElementAdvancedMappings: associationedElements,
                additionalFolders: outputTarget.ExecutionContext.Settings.GetCQRSSettings().ConsolidateCommandQueryAssociatedFilesIntoSingleFile()
                    ? Array.Empty<string>()
                    : new[] { model.GetConceptName() })
        {
            FulfillsRole(TemplateRoles.Application.Validation.Command);
            GenericRequestValidators.AddTypeSources(this, model.InternalElement);
            GenericRequestValidators.IncludeClosedBaseValidator(this, model.InternalElement, TemplateId, CommandModelsTemplate.TemplateId);
        }

        protected override string ConfigureGenericParameters(CSharpClass @class, string toValidateTypeName)
        {
            return GenericRequestValidators.ConfigureGenericParameters(this, @class, Model.InternalElement, toValidateTypeName, CqrsGenericConstraintRules.MediatR);
        }

        public static void Configure(CSharpTemplateBase<CommandModel> template, IEnumerable<IAssociationEnd> associationedElements)
        {
            GenericRequestValidators.IncludeClosedBaseValidator((ICSharpFileBuilderTemplate)template, template.Model.InternalElement, TemplateId, CommandModelsTemplate.TemplateId);
            template.ConfigureForValidation(
                dtoModel: new DTOModel(template.Model.InternalElement),
                toValidateTemplateId: CommandModelsTemplate.TemplateId,
                modelParameterName: "command",
                dtoTemplateId: TemplateRoles.Application.Contracts.Dto,
                dtoValidatorTemplateId: TemplateRoles.Application.Validation.Dto,
                validatorProviderInterfaceTemplateId: "Application.Common.ValidatorProviderInterface",
                uniqueConstraintValidationEnabled: template.ExecutionContext.Settings.GetFluentValidationApplicationLayer().UniqueConstraintValidation().IsDefaultEnabled(),
                repositoryInjectionEnabled: true,
                customValidationEnabled: true,
                associationedElements: associationedElements,
                configureGenericParameters: (@class, toValidateTypeName) => GenericRequestValidators.ConfigureGenericParameters(template, @class, template.Model.InternalElement, toValidateTypeName, CqrsGenericConstraintRules.MediatR));
        }

        public override bool CanRunTemplate()
        {
            return base.CanRunTemplate() && !ExecutionContext.Settings.GetCQRSSettings().ConsolidateCommandQueryAssociatedFilesIntoSingleFile();
        }
    }
}