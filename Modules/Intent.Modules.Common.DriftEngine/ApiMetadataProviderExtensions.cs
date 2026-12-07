using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiMetadataProviderExtensions", Version = "1.0")]

namespace Intent.Common.DriftEngine.Api
{
    public static class ApiMetadataProviderExtensions
    {
        public static IList<GuardrailsModel> GetGuardrailsModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(GuardrailsModel.SpecializationTypeId)
                .Select(x => new GuardrailsModel(x))
                .ToList();
        }

        public static IList<MustBeModelledModel> GetMustBeModelledModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(MustBeModelledModel.SpecializationTypeId)
                .Select(x => new MustBeModelledModel(x))
                .ToList();
        }

        public static IList<RuleExceptionModel> GetRuleExceptionModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(RuleExceptionModel.SpecializationTypeId)
                .Select(x => new RuleExceptionModel(x))
                .ToList();
        }

    }
}