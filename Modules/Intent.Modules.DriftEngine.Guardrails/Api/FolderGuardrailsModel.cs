using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.Modules.Common.Types.Api;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiElementExtensionModel", Version = "1.0")]

namespace Intent.DriftEngine.Guardrails.Api
{
    [IntentManaged(Mode.Fully, Signature = Mode.Fully)]
    public class FolderGuardrailsModel : FolderModel
    {
        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public FolderGuardrailsModel(IElement element) : base(element)
        {
        }

        public IList<BannedAPIModel> BannedAPIs => _element.ChildElements
            .GetElementsOfType(BannedAPIModel.SpecializationTypeId)
            .Select(x => new BannedAPIModel(x))
            .ToList();

        public IList<DependencyRestrictionModel> DependencyRestrictions => _element.ChildElements
            .GetElementsOfType(DependencyRestrictionModel.SpecializationTypeId)
            .Select(x => new DependencyRestrictionModel(x))
            .ToList();

        public IList<NewPackagesModel> Packages => _element.ChildElements
            .GetElementsOfType(NewPackagesModel.SpecializationTypeId)
            .Select(x => new NewPackagesModel(x))
            .ToList();

        public IList<ProtectedFilesModel> ProtectedFiles => _element.ChildElements
            .GetElementsOfType(ProtectedFilesModel.SpecializationTypeId)
            .Select(x => new ProtectedFilesModel(x))
            .ToList();

        public IList<LayerModel> Layers => _element.ChildElements
            .GetElementsOfType(LayerModel.SpecializationTypeId)
            .Select(x => new LayerModel(x))
            .ToList();

        public IList<ContractCompatibilityModel> ContractCompatibilities => _element.ChildElements
            .GetElementsOfType(ContractCompatibilityModel.SpecializationTypeId)
            .Select(x => new ContractCompatibilityModel(x))
            .ToList();

        public IList<SlicesModel> Slices => _element.ChildElements
            .GetElementsOfType(SlicesModel.SpecializationTypeId)
            .Select(x => new SlicesModel(x))
            .ToList();

        public IList<NamingAndPlacementModel> NamingAndPlacements => _element.ChildElements
            .GetElementsOfType(NamingAndPlacementModel.SpecializationTypeId)
            .Select(x => new NamingAndPlacementModel(x))
            .ToList();

        public IList<RequiredShapeModel> RequiredShapes => _element.ChildElements
            .GetElementsOfType(RequiredShapeModel.SpecializationTypeId)
            .Select(x => new RequiredShapeModel(x))
            .ToList();

        public IList<EndpointSecurityModel> EndpointSecurities => _element.ChildElements
            .GetElementsOfType(EndpointSecurityModel.SpecializationTypeId)
            .Select(x => new EndpointSecurityModel(x))
            .ToList();

        public IList<ReadOnlyQueriesModel> ReadOnlyQueries => _element.ChildElements
            .GetElementsOfType(ReadOnlyQueriesModel.SpecializationTypeId)
            .Select(x => new ReadOnlyQueriesModel(x))
            .ToList();

        public IList<AggregateBoundariesModel> AggregateBoundaries => _element.ChildElements
            .GetElementsOfType(AggregateBoundariesModel.SpecializationTypeId)
            .Select(x => new AggregateBoundariesModel(x))
            .ToList();

        public IList<SuppressionsNeedAReasonModel> SuppressionsNeedAReasons => _element.ChildElements
            .GetElementsOfType(SuppressionsNeedAReasonModel.SpecializationTypeId)
            .Select(x => new SuppressionsNeedAReasonModel(x))
            .ToList();

        public IList<NoPlaceholdersModel> NoPlaceholders => _element.ChildElements
            .GetElementsOfType(NoPlaceholdersModel.SpecializationTypeId)
            .Select(x => new NoPlaceholdersModel(x))
            .ToList();

        public IList<NoSwallowedExceptionsModel> NoSwallowedExceptions => _element.ChildElements
            .GetElementsOfType(NoSwallowedExceptionsModel.SpecializationTypeId)
            .Select(x => new NoSwallowedExceptionsModel(x))
            .ToList();

    }
}