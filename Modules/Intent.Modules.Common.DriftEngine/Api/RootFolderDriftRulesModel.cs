using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modelers.CodebaseStructure.Api;
using Intent.Modules.Common;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiPackageExtensionModel", Version = "1.0")]

namespace Intent.Common.DriftEngine.Api
{
    [IntentManaged(Mode.Merge)]
    public class RootFolderDriftRulesModel : RootFolderModel
    {
        [IntentManaged(Mode.Ignore)]
        public RootFolderDriftRulesModel(IPackage package) : base(package)
        {
        }

        [IntentManaged(Mode.Fully)]
        public GuardrailsModel Guardrails => UnderlyingPackage.ChildElements
            .GetElementsOfType(GuardrailsModel.SpecializationTypeId)
            .Select(x => new GuardrailsModel(x))
            .SingleOrDefault();

    }
}