using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modelers.Services.Api;
using Intent.Modelers.Services.CQRS.Api;
using Intent.Modules.Application.Cqrs.Shared;
using Intent.Modules.Application.FluentValidation.Settings;
using Intent.Modules.Application.MediatR.Templates.CommandModels;
using Intent.Modules.Common;
using Intent.Modules.Common.Registrations;
using Intent.Modules.Constants;
using Intent.Modules.FluentValidation.Shared;
using Intent.Registrations;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: IntentTemplate("Intent.ModuleBuilder.TemplateRegistration.Custom", Version = "1.0")]

namespace Intent.Modules.Application.MediatR.FluentValidation.Templates.CommandValidator
{
    [IntentManaged(Mode.Merge, Body = Mode.Merge, Signature = Mode.Fully)]
    public class CommandValidatorTemplateRegistration : ITemplateRegistration
    {
        private readonly IMetadataManager _metadataManager;
        private const string CommandTypeId = "ccf14eb6-3a55-4d81-b5b9-d27311c70cb9";

        public CommandValidatorTemplateRegistration(IMetadataManager metadataManager)
        {
            _metadataManager = metadataManager;
        }

        public string TemplateId => CommandValidatorTemplate.TemplateId;

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public void DoRegistration(ITemplateInstanceRegistry registry, IApplication applicationManager)
        {
            var dtoFields = _metadataManager.Services(applicationManager).GetElementsOfType(CommandTypeId)
                .SelectMany(s => s.ChildElements.Where(p => p.SpecializationTypeId == DTOFieldModel.SpecializationTypeId));

            // A generic Command (IdentifiedCommand<T, R>) gets a generic validator, which assembly scanning never
            // registers; a closed use's validator includes it (see GenericRequestValidators).
            var models = _metadataManager.Services(applicationManager).GetCommandModels().ToList();

            // only if it could parse the setting and the outcome was false (i.e. don't create stubs) do we do the validation rules check
            if (bool.TryParse(applicationManager.Settings.GetSetting("459a4008-350c-42ec-b43d-9c85000babc0", "c467d8e6-1aaf-4b19-9e76-9d419e1c0b74")?.Value, out var result) && result == false)
            {
                bool HasValidationRules(CommandModel model)
                {
                    IElement advancedMappingSource = GetAdvancedMappings(dtoFields, model);

                    return ValidationRulesExtensions.HasValidationRules(
                        dtoModel: new DTOModel(model.InternalElement),
                        dtoTemplateId: CommandModelsTemplate.TemplateId,
                        dtoValidatorTemplateId: TemplateRoles.Application.Validation.Dto,
                        uniqueConstraintValidationEnabled: applicationManager.Settings.GetFluentValidationApplicationLayer().UniqueConstraintValidation().IsDefaultEnabled(),
                        customValidationEnabled: true,
                        sourceElementAdvancedMappings: advancedMappingSource?.AssociatedElements);
                }

                // A closed use with no rules of its own still needs a validator to include its base's rules
                models = models.Where(x => HasValidationRules(x) ||
                                           (CqrsGenericRequestHelpers.GetClosedUse(x.InternalElement) is { } closedUse &&
                                            HasValidationRules(new CommandModel(closedUse.Base)))).ToList();
            }

            foreach (var model in models)
            {
                IElement advancedMappingSource = GetAdvancedMappings(dtoFields, model);

                registry.RegisterTemplate(TemplateId,
                    project => new CommandValidatorTemplate(
                        project,
                        model,
                        advancedMappingSource?.AssociatedElements));
            }
        }

        private static IElement GetAdvancedMappings(IEnumerable<IElement> dtoFields, CommandModel model)
        {
            // check to see if parent has advanced mapping
            var matchingReferenceFields = dtoFields.Where(f => f.ParentId == model.Id);

            var commandsOrQueries = matchingReferenceFields
                .Select(f => f.ParentElement)
                .Distinct()
                .ToArray();

            var advancedMappingSource = commandsOrQueries.Length switch
            {
                0 => null,
                1 => commandsOrQueries[0],
                _ => null,
            };

            return advancedMappingSource;
        }
    }
}