using System.Linq;
using Intent.Engine;
using Intent.Modules.AspNetCore.Scalar.Templates;
using Intent.Modules.AspNetCore.Scalar.Templates.OpenApiConfiguration;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.AppStartup;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Configuration;
using Intent.Modules.Common.CSharp.DependencyInjection;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.VisualStudio;
using Intent.Modules.Common.Plugins;
using Intent.Modules.Common.Templates;
using Intent.Plugins.FactoryExtensions;
using Intent.RoslynWeaver.Attributes;
using Intent.Utils;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.FactoryExtension", Version = "1.0")]

namespace Intent.Modules.AspNetCore.Scalar.FactoryExtensions
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ScalarStartupConfigurationExtension : FactoryExtensionBase
    {
        private const string ApiVersionSwaggerGenOptionsTemplateId = "Intent.AspNetCore.Versioning.ApiVersionSwaggerGenOptions";

        public override string Id => "Intent.AspNetCore.Scalar.ScalarStartupConfigurationExtension";

        [IntentManaged(Mode.Ignore)]
        public override int Order => 0;

        protected override void OnAfterTemplateRegistrations(IApplication application)
        {
            // ASP.NET Core Versioning's Swashbuckle options have no place alongside Microsoft.AspNetCore.OpenApi,
            // in whichever host they were registered.
            foreach (var template in application.FindTemplateInstances<ICSharpFileBuilderTemplate>(ApiVersionSwaggerGenOptionsTemplateId))
            {
                template.CanRun = false;
            }

            var configurationTemplates = application.FindTemplateInstances<ICSharpFileBuilderTemplate>(OpenApiConfigurationTemplate.TemplateId).ToList();

            // An application can have several ASP.NET Core hosts; each one is configured from its own templates.
            foreach (var template in application.FindTemplateInstances<IAppStartupTemplate>(IAppStartupTemplate.RoleName))
            {
                var project = template.OutputTarget.GetProject();
                if (!project.HasMicrosoftNetSdkWeb())
                {
                    continue;
                }

                // Matched on the project rather than by accessibility: without modelled project references every
                // output target is accessible to every other, so the other hosts' configurations would match too.
                var configurationTemplate = configurationTemplates.FirstOrDefault(x => x.OutputTarget.GetProject()?.Id == project.Id);
                if (configurationTemplate is null)
                {
                    Logging.Log.Warning($"Scalar is not configured for '{project.Name}': it has no " +
                        $"'{OpenApiConfigurationTemplate.TemplateId}' Template Output. Add one in the Codebase Structure " +
                        "designer to expose Scalar from this host.");
                    continue;
                }

                ConfigureHost(template, configurationTemplate);
            }
        }

        private static void ConfigureHost(IAppStartupTemplate template, ICSharpFileBuilderTemplate configurationTemplate)
        {
            var startupTemplate = (IntentTemplateBase)template;
            startupTemplate.AddTemplateDependency(OpenApiConfigurationTemplate.TemplateId);
            template.AddUsing(configurationTemplate.Namespace);

            template.OutputTarget.EmitDefaultLaunchUrlPathRequest("scalar/v1");

            if (HttpQueryHelper.NeedsHttpQueryOpenApi(template.OutputTarget))
            {
                // Answers /openapi/{documentName}.json as OpenAPI 3.2 ahead of MapOpenApi (priority 0), after UseAuthorization (-5).
                // Emitted from this host's startup so only this host, whose OpenApiConfiguration defines the method, calls it.
                startupTemplate.EmitOrPublish(
                    ApplicationBuilderRegistrationRequest.ToRegister(extensionMethodName: "UseHttpQueryOpenApi")
                        .WithPriority(-2));
            }

            template.CSharpFile.AfterBuild(_ =>
            {
                var startup = template.StartupFile;

                template.AddUsing("Scalar.AspNetCore");

                startup.AddServiceConfiguration(ctx => $"{ctx.Services}.ConfigureOpenApi();");

                startup.ConfigureEndpoints((statements, context) =>
                {
                    statements.InsertStatement(0, (CSharpStatement)$"{context.Endpoints}.MapOpenApi();");
                    statements.InsertStatement(0, (CSharpStatement)$"{context.Endpoints}.MapScalarApiReference();");
                });
            }, 999);
        }
    }
}
