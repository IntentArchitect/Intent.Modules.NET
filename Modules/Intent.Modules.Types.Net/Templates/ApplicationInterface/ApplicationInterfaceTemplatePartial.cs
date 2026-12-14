using System;
using System.Collections.Generic;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Types.Net.Templates.ApplicationInterface
{
    /// <summary>An interface modelled in the Services designer, generated into the Application project.</summary>
    [IntentManaged(Mode.Ignore)]
    public partial class ApplicationInterfaceTemplate : InterfaceTemplateBase
    {
        public const string TemplateId = "Intent.Types.Net.ApplicationInterface";

        public ApplicationInterfaceTemplate(IOutputTarget outputTarget, IElement model, bool isCopy = false) : base(TemplateId, outputTarget, model, isCopy)
        {
        }
    }
}
