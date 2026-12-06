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

    }
}