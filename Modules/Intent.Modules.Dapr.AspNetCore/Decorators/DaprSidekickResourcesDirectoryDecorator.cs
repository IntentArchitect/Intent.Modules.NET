using Intent.Engine;
using Intent.Modules.VisualStudio.Projects.Templates.CoreWeb.AppSettings;
using Intent.RoslynWeaver.Attributes;
using Newtonsoft.Json.Linq;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.TemplateDecorator", Version = "1.0")]

namespace Intent.Modules.Dapr.AspNetCore.Decorators
{
    [IntentManaged(Mode.Merge)]
    public class DaprSidekickResourcesDirectoryDecorator : AppSettingsDecorator
    {
        [IntentManaged(Mode.Fully)]
        public const string DecoratorId = "Intent.Dapr.AspNetCore.DaprSidekickResourcesDirectoryDecorator";

        [IntentManaged(Mode.Fully)]
        private readonly AppSettingsTemplate _template;
        [IntentManaged(Mode.Fully)]
        private readonly IApplication _application;

        [IntentManaged(Mode.Fully, Body = Mode.Fully)]
        public DaprSidekickResourcesDirectoryDecorator(AppSettingsTemplate template, IApplication application)
        {
            _template = template;
            _application = application;
        }

        // Earlier versions of this module wrote "ComponentsDirectory", which Dapr Sidekick deprecates: with it, daprd
        // also gets the user-level resources path and loads only the components in the user's .dapr/components folder.
        // This renames the setting to "ResourcesDirectory" and keeps its path, unless the app already sets
        // "ResourcesDirectory" itself.
        public override void UpdateSettings(AppSettingsEditor appSettings)
        {
            if (((JObject)appSettings.Value).SelectToken("DaprSidekick.Sidecar") is not JObject sidecar ||
                sidecar.Property("ComponentsDirectory") is not { } componentsDirectory ||
                sidecar.Property("ResourcesDirectory") is not null)
            {
                return;
            }

            componentsDirectory.Replace(new JProperty("ResourcesDirectory", componentsDirectory.Value));
        }
    }
}