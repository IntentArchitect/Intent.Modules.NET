using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modelers.CodebaseStructure.Api;
using Intent.Modules.Common;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiPackageExtensionModel", Version = "1.0")]

namespace Intent.DriftEngine.Guardrails.Api
{
    [IntentManaged(Mode.Merge)]
    public class RootFolderGuardrailsModel : RootFolderModel
    {
        [IntentManaged(Mode.Ignore)]
        public RootFolderGuardrailsModel(IPackage package) : base(package)
        {
        }

        [IntentManaged(Mode.Fully)]
        public IList<BannedAPIModel> BannedAPIs => UnderlyingPackage.ChildElements
            .GetElementsOfType(BannedAPIModel.SpecializationTypeId)
            .Select(x => new BannedAPIModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<DependencyRestrictionModel> DependencyRestrictions => UnderlyingPackage.ChildElements
            .GetElementsOfType(DependencyRestrictionModel.SpecializationTypeId)
            .Select(x => new DependencyRestrictionModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<NewPackagesModel> Packages => UnderlyingPackage.ChildElements
            .GetElementsOfType(NewPackagesModel.SpecializationTypeId)
            .Select(x => new NewPackagesModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<ProtectedFilesModel> ProtectedFiles => UnderlyingPackage.ChildElements
            .GetElementsOfType(ProtectedFilesModel.SpecializationTypeId)
            .Select(x => new ProtectedFilesModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<ContractCompatibilityModel> ContractCompatibilities => UnderlyingPackage.ChildElements
            .GetElementsOfType(ContractCompatibilityModel.SpecializationTypeId)
            .Select(x => new ContractCompatibilityModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<NamingAndPlacementModel> NamingAndPlacements => UnderlyingPackage.ChildElements
            .GetElementsOfType(NamingAndPlacementModel.SpecializationTypeId)
            .Select(x => new NamingAndPlacementModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<RequiredShapeModel> RequiredShapes => UnderlyingPackage.ChildElements
            .GetElementsOfType(RequiredShapeModel.SpecializationTypeId)
            .Select(x => new RequiredShapeModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<EndpointSecurityModel> EndpointSecurities => UnderlyingPackage.ChildElements
            .GetElementsOfType(EndpointSecurityModel.SpecializationTypeId)
            .Select(x => new EndpointSecurityModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<ReadOnlyQueriesModel> ReadOnlyQueries => UnderlyingPackage.ChildElements
            .GetElementsOfType(ReadOnlyQueriesModel.SpecializationTypeId)
            .Select(x => new ReadOnlyQueriesModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<AggregateBoundariesModel> AggregateBoundaries => UnderlyingPackage.ChildElements
            .GetElementsOfType(AggregateBoundariesModel.SpecializationTypeId)
            .Select(x => new AggregateBoundariesModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<SuppressionsNeedAReasonModel> SuppressionsNeedAReasons => UnderlyingPackage.ChildElements
            .GetElementsOfType(SuppressionsNeedAReasonModel.SpecializationTypeId)
            .Select(x => new SuppressionsNeedAReasonModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<NoPlaceholdersModel> NoPlaceholders => UnderlyingPackage.ChildElements
            .GetElementsOfType(NoPlaceholdersModel.SpecializationTypeId)
            .Select(x => new NoPlaceholdersModel(x))
            .ToList();

        [IntentManaged(Mode.Fully)]
        public IList<NoSwallowedExceptionsModel> NoSwallowedExceptions => UnderlyingPackage.ChildElements
            .GetElementsOfType(NoSwallowedExceptionsModel.SpecializationTypeId)
            .Select(x => new NoSwallowedExceptionsModel(x))
            .ToList();

    }
}