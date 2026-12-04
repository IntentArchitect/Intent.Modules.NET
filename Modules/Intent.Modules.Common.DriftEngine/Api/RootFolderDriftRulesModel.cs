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
        public IList<MustBeModelledModel> MustBeModelleds => UnderlyingPackage.ChildElements
            .GetElementsOfType(MustBeModelledModel.SpecializationTypeId)
            .Select(x => new MustBeModelledModel(x))
            .ToList();

    }
}