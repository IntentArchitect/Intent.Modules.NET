using System;
using System.Linq;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Plugins;
using Intent.Modules.Common.Templates;
using Intent.Modules.Types.Net.Templates;
using Intent.Plugins.FactoryExtensions;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.FactoryExtension", Version = "1.0")]

namespace Intent.Modules.Types.Net.FactoryExtensions
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class InterfaceImplementation : FactoryExtensionBase
    {
        public override string Id => "Intent.Types.Net.InterfaceImplementation";

        [IntentManaged(Mode.Ignore)]
        public override int Order => 0;

        [IntentManaged(Mode.Ignore)]
        protected override void OnAfterTemplateRegistrations(IApplication application)
        {
            var implementerIds = Implementers.All.ToHashSet(StringComparer.Ordinal);
            var templates = application.OutputTargets
                .SelectMany(x => x.TemplateInstances)
                .OfType<IntentTemplateBase>()
                .Where(x => x.HasTypeResolver())
                .ToArray();

            foreach (var template in templates)
            {
                foreach (var interfaceTemplateId in InterfacePlacement.TemplateIds)
                {
                    template.AddTypeSource(interfaceTemplateId);
                }
            }

            foreach (var template in templates.Where(x => implementerIds.Contains(x.Id)))
            {
                if (template is not ICSharpFileBuilderTemplate fileBuilderTemplate ||
                    (template as ITemplateWithModel)?.Model is not IElementWrapper model)
                {
                    continue;
                }

                var interfaces = model.InternalElement.ImplementedInterfaces();
                if (interfaces.Count == 0)
                {
                    continue;
                }

                fileBuilderTemplate.CSharpFile.OnBuild(file =>
                {
                    // DTOs, Commands, Queries and messages may be emitted as records (a CSharpRecord is a CSharpClass).
                    var @class = file.Classes.FirstOrDefault() ?? file.Records.FirstOrDefault();
                    if (@class == null)
                    {
                        return;
                    }

                    foreach (var @interface in interfaces)
                    {
                        var instance = InterfaceTemplateBase.FindInterfaceInstance(application, template.OutputTarget, @interface);
                        // No instance: an existing C# interface (or one with no output here). The type resolver reads
                        // the "C#" stereotype's Type and Namespace and adds the using.
                        @class.ImplementsInterface(instance != null ? template.GetTypeName(instance) ?? @interface.Name : template.GetTypeName(@interface));
                    }
                });
            }
        }
    }
}
