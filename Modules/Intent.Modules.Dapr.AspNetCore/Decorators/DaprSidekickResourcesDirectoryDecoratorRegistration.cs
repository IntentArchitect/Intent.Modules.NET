using System.ComponentModel;
using Intent.Engine;
using Intent.Modules.Common.Registrations;
using Intent.Modules.VisualStudio.Projects.Templates.CoreWeb.AppSettings;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.TemplateDecoratorRegistration", Version = "1.0")]

namespace Intent.Modules.Dapr.AspNetCore.Decorators
{
    [Description(DaprSidekickResourcesDirectoryDecorator.DecoratorId)]
    public class DaprSidekickResourcesDirectoryDecoratorRegistration : DecoratorRegistration<AppSettingsTemplate, AppSettingsDecorator>
    {
        [IntentManaged(Mode.Fully)]
        public override AppSettingsDecorator CreateDecoratorInstance(AppSettingsTemplate template, IApplication application)
        {
            return new DaprSidekickResourcesDirectoryDecorator(template, application);
        }

        public override string DecoratorId => DaprSidekickResourcesDirectoryDecorator.DecoratorId;
    }
}