using System.Collections.Generic;
using Intent.Modules.Common.Templates;
using Intent.Modules.Types.Net.Templates.ApplicationInterface;
using Intent.Modules.Types.Net.Templates.BlazorInterface;
using Intent.Modules.Types.Net.Templates.DomainInterface;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: DefaultIntentManaged(Mode.Fully, Targets = Targets.Usings)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.TemplateExtensions", Version = "1.0")]

namespace Intent.Modules.Types.Net.Templates
{
    public static class TemplateExtensions
    {
        public static string GetApplicationInterfaceName(this IIntentTemplate template)
        {
            return template.GetTypeName(ApplicationInterfaceTemplate.TemplateId);
        }

        public static string GetBlazorInterfaceName(this IIntentTemplate template)
        {
            return template.GetTypeName(BlazorInterfaceTemplate.TemplateId);
        }

        public static string GetDomainInterfaceName(this IIntentTemplate template)
        {
            return template.GetTypeName(DomainInterfaceTemplate.TemplateId);
        }

    }
}