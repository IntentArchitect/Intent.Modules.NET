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

namespace Intent.Modules.Blazor.FluentValidation.Templates.ModelDefinitionValidator
{
    [IntentManaged(Mode.Merge, Body = Mode.Merge, Signature = Mode.Fully)]
    public class ModelDefinitionValidatorTemplateRegistration : FilePerModelTemplateRegistration<ContractModel>
    {
        private readonly IMetadataManager _metadataManager;

        public ModelDefinitionValidatorTemplateRegistration(IMetadataManager metadataManager)
        {
            _metadataManager = metadataManager;
        }

        public override string TemplateId => ModelDefinitionValidatorTemplate.TemplateId;

        [IntentManaged(Mode.Fully)]
        public override ITemplate CreateTemplateInstance(IOutputTarget outputTarget, ContractModel model)
        {
            return new ModelDefinitionValidatorTemplate(outputTarget, model);
        }

        [IntentManaged(Mode.Merge, Body = Mode.Ignore, Signature = Mode.Fully)]
        public override IEnumerable<ContractModel> GetModels(IApplication application)
        {
            // Every Contract, including one nested in a Page, Dialog or Component. Intent.Blazor emits a nested Contract
            // as a nested class in that screen's code-behind rather than a file of its own, and the validator still
            // resolves it (e.g. AbstractValidator<MyPage.MyModel>). Do not narrow this to Blazor's own Contract filter.
            return _metadataManager.UserInterface(application).GetContractModels();
        }
    }
}