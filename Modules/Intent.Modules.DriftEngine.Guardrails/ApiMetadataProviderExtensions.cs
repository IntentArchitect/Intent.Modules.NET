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
        public static IList<AggregateBoundariesModel> GetAggregateBoundariesModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(AggregateBoundariesModel.SpecializationTypeId)
                .Select(x => new AggregateBoundariesModel(x))
                .ToList();
        }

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

        public static IList<EndpointSecurityModel> GetEndpointSecurityModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(EndpointSecurityModel.SpecializationTypeId)
                .Select(x => new EndpointSecurityModel(x))
                .ToList();
        }

        public static IList<LayerModel> GetLayerModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(LayerModel.SpecializationTypeId)
                .Select(x => new LayerModel(x))
                .ToList();
        }

        public static IList<NamingAndPlacementModel> GetNamingAndPlacementModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(NamingAndPlacementModel.SpecializationTypeId)
                .Select(x => new NamingAndPlacementModel(x))
                .ToList();
        }

        public static IList<NewPackagesModel> GetNewPackagesModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(NewPackagesModel.SpecializationTypeId)
                .Select(x => new NewPackagesModel(x))
                .ToList();
        }

        public static IList<NoPlaceholdersModel> GetNoPlaceholdersModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(NoPlaceholdersModel.SpecializationTypeId)
                .Select(x => new NoPlaceholdersModel(x))
                .ToList();
        }

        public static IList<NoSwallowedExceptionsModel> GetNoSwallowedExceptionsModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(NoSwallowedExceptionsModel.SpecializationTypeId)
                .Select(x => new NoSwallowedExceptionsModel(x))
                .ToList();
        }

        public static IList<ProtectedFilesModel> GetProtectedFilesModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(ProtectedFilesModel.SpecializationTypeId)
                .Select(x => new ProtectedFilesModel(x))
                .ToList();
        }

        public static IList<ReadOnlyQueriesModel> GetReadOnlyQueriesModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(ReadOnlyQueriesModel.SpecializationTypeId)
                .Select(x => new ReadOnlyQueriesModel(x))
                .ToList();
        }

        public static IList<RequiredShapeModel> GetRequiredShapeModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(RequiredShapeModel.SpecializationTypeId)
                .Select(x => new RequiredShapeModel(x))
                .ToList();
        }

        public static IList<SlicesModel> GetSlicesModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(SlicesModel.SpecializationTypeId)
                .Select(x => new SlicesModel(x))
                .ToList();
        }

        public static IList<SuppressionsNeedAReasonModel> GetSuppressionsNeedAReasonModels(this IDesigner designer)
        {
            return designer.GetElementsOfType(SuppressionsNeedAReasonModel.SpecializationTypeId)
                .Select(x => new SuppressionsNeedAReasonModel(x))
                .ToList();
        }

    }
}