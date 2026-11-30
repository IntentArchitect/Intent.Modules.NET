using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modelers.UI.Api;
using Intent.Modules.Common;
using Intent.Modules.Common.Registrations;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.TemplateRegistration.FilePerModel", Version = "1.0")]

namespace Intent.Modules.Blazor.Templates.Templates.Client.ModelDefinition
{
    [IntentManaged(Mode.Merge, Body = Mode.Merge, Signature = Mode.Fully)]
    public class ModelDefinitionTemplateRegistration : FilePerModelTemplateRegistration<ContractModel>
    {
        private readonly IMetadataManager _metadataManager;

        public ModelDefinitionTemplateRegistration(IMetadataManager metadataManager)
        {
            _metadataManager = metadataManager;
        }

        public override string TemplateId => ModelDefinitionTemplate.TemplateId;

        [IntentManaged(Mode.Fully)]
        public override ITemplate CreateTemplateInstance(IOutputTarget outputTarget, ContractModel model)
        {
            return new ModelDefinitionTemplate(outputTarget, model);
        }

        [IntentManaged(Mode.Merge, Body = Mode.Ignore, Signature = Mode.Fully)]
        public override IEnumerable<ContractModel> GetModels(IApplication application)
        {
            // A Contract nested in a screen is emitted as a nested class in that screen's code-behind, so it must
            // not also get a file of its own. Under Modelers.UI 1.x every screen was a Component, so the single
            // IsComponentModel() check covered pages and dialogs too; 2.0 splits them into Page, Dialog and
            // Component, each with its own "Add Contract" option, so all three have to be excluded here.
            return _metadataManager.UserInterface(application).GetContractModels()
                .Where(x =>
                {
                    var parent = x.InternalElement.ParentElement;
                    return !parent.IsPageModel() && !parent.IsDialogModel() && !parent.IsComponentModel();
                })
                .ToList();
        }
    }
}