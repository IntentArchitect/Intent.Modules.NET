using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.Modules.Common.Types.Api;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiElementExtensionModel", Version = "1.0")]

namespace Intent.Common.DriftEngine.Api
{
    [IntentManaged(Mode.Fully, Signature = Mode.Fully)]
    public class FolderDriftRulesModel : FolderModel
    {
        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public FolderDriftRulesModel(IElement element) : base(element)
        {
        }

        public IList<MustBeModelledModel> MustBeModelleds => _element.ChildElements
            .GetElementsOfType(MustBeModelledModel.SpecializationTypeId)
            .Select(x => new MustBeModelledModel(x))
            .ToList();

    }
}