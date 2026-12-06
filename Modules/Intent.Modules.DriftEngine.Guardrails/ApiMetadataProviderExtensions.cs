using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiMetadataProviderExtensions", Version = "1.0")]

namespace Intent.DriftEngine.Guardrails.Api
{
    public static class ApiMetadataProviderExtensions
    {
        public static IList<BannedAPIModel> GetBannedAPIModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(BannedAPIModel.SpecializationTypeId)
                .Select(x => new BannedAPIModel(x))
                .ToList();
        }

        public static IList<ContractCompatibilityModel> GetContractCompatibilityModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(ContractCompatibilityModel.SpecializationTypeId)
                .Select(x => new ContractCompatibilityModel(x))
                .ToList();
        }

        public static IList<DependencyRestrictionModel> GetDependencyRestrictionModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(DependencyRestrictionModel.SpecializationTypeId)
                .Select(x => new DependencyRestrictionModel(x))
                .ToList();
        }

        public static IList<LayerModel> GetLayerModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(LayerModel.SpecializationTypeId)
                .Select(x => new LayerModel(x))
                .ToList();
        }

        public static IList<NewPackagesModel> GetNewPackagesModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(NewPackagesModel.SpecializationTypeId)
                .Select(x => new NewPackagesModel(x))
                .ToList();
        }

        public static IList<ProtectedFilesModel> GetProtectedFilesModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(ProtectedFilesModel.SpecializationTypeId)
                .Select(x => new ProtectedFilesModel(x))
                .ToList();
        }

    }
}