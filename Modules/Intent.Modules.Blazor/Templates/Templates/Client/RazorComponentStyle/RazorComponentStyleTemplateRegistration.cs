using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Blazor.Api;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modelers.UI.Api;
using Intent.Modules.Common;
using Intent.Modules.Common.Registrations;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.TemplateRegistration.FilePerModel", Version = "1.0")]

namespace Intent.Modules.Blazor.Templates.Templates.Client.RazorComponentStyle
{
    [IntentManaged(Mode.Merge, Body = Mode.Merge, Signature = Mode.Fully)]
    public class RazorComponentStyleTemplateRegistration : FilePerModelTemplateRegistration<IUIElementModel>
    {
        private readonly IMetadataManager _metadataManager;

        public RazorComponentStyleTemplateRegistration(IMetadataManager metadataManager)
        {
            _metadataManager = metadataManager;
        }

        public override string TemplateId => RazorComponentStyleTemplate.TemplateId;

        [IntentManaged(Mode.Fully)]
        public override ITemplate CreateTemplateInstance(IOutputTarget outputTarget, IUIElementModel model)
        {
            return new RazorComponentStyleTemplate(outputTarget, model);
        }

        [IntentManaged(Mode.Merge, Body = Mode.Ignore, Signature = Mode.Fully)]
        public override IEnumerable<IUIElementModel> GetModels(IApplication application)
        {
            // Every client-rendered screen gets a companion CSS-isolation file. Under Modelers.UI 1.x a Page and a
            // Dialog WERE Components, so GetComponentModels() covered all three; in 2.0 it returns only plain
            // Components. Narrowing to that silently stops emitting e.g. Home.razor.css for an existing
            // application — and the Software Factory then stages the developer's scoped CSS for deletion.
            var designer = _metadataManager.UserInterface(application);
            return designer.GetPageModels().Cast<IUIElementModel>()
                .Concat(designer.GetDialogModels())
                .Concat(designer.GetComponentModels())
                .Where(model => !Api.UIElementStereotypes.HasRenderOnServer(model));
        }
    }
}
