using Intent.Engine;
using Intent.Modelers.UI.Api;
using Intent.Modules.Blazor.Settings;
using Intent.Modules.Common;
using Intent.Modules.Common.Templates;
using Intent.Modules.Constants;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Intent.Modules.Blazor.Templates
{
    internal class TemplateHelper
    {
        // The component-library modules this module stands down for: when one is installed it owns the Home
        // page seed and the app's stylesheet, so Intent.Blazor writes neither. Listed by module id because
        // Intent.Modelers.UI.Core, the old shared marker every library installed, is legacy and no library
        // depends on it any more. A new component library must be added here.
        private static readonly string[] ComponentLibraryModuleIds =
            [
            "Intent.Blazor.Components.MudBlazor"
            ];

        internal static bool ComponentLibraryInstalled(IApplication application)
        {
            return application.InstalledModules.Any(x => ComponentLibraryModuleIds.Contains(x.ModuleId));
        }

        // The Show Dialog code RazorFileExtensions generates calls MudBlazor's dialog API (IDialogService,
        // DialogParameters, DialogOptions), so it is generated only when MudBlazor itself is installed, not
        // merely any component library.
        private const string MudBlazorModuleId = "Intent.Blazor.Components.MudBlazor";

        internal static bool MudBlazorInstalled(ISoftwareFactoryExecutionContext executionContext)
        {
            return executionContext.InstalledModules.Any(x => x.ModuleId == MudBlazorModuleId);
        }

        private const string AuthenticationModuleId = "Intent.Blazor.Authentication";

        /// <summary>
        /// Whether the generated Routes use <c>AuthorizeRouteView</c> rather than <c>RouteView</c>: a page is
        /// effectively Secured, or Intent.Blazor.Authentication is installed. The single source of truth for that
        /// condition, shared by RoutesRazorTemplate and AnonymousAuthenticationStateProviderTemplate.
        /// </summary>
        /// <remarks>
        /// "Effectively" because a Secured folder or package secures everything in it, so the stereotype is not
        /// looked for on the element alone. Only the Layout, Page, Dialog and Component elements are asked: other
        /// elements (operations, properties) take no part in routing.
        /// </remarks>
        internal static bool RoutesUseAuthorizeRouteView(ISoftwareFactoryExecutionContext executionContext)
        {
            return executionContext.InstalledModules.Any(m => m.ModuleId == AuthenticationModuleId) ||
                   executionContext.MetadataManager.UserInterface(executionContext.GetApplicationConfig().Id)
                       .Elements
                       .Where(e => e.IsLayoutModel() || e.IsPageModel() || e.IsDialogModel() || e.IsComponentModel())
                       .Any(e => e.GetSecurity().IsSecured);
        }

        /// <summary>
        /// Whether the WebAssembly host needs the generated anonymous <c>AuthenticationStateProvider</c>.
        /// </summary>
        /// <remarks>
        /// <c>AuthorizeRouteView</c> needs an <c>AuthenticationStateProvider</c>. ASP.NET Core registers one for
        /// Interactive Server, and Intent.Blazor.Authentication registers its own, but a WebAssembly host has none:
        /// with WebAssembly or Auto, a Secured page and no Authentication module, every page failed to render
        /// ("There is no registered service of type AuthenticationStateProvider"). The anonymous provider makes
        /// Secured pages deny everyone, as they do under Interactive Server.
        /// </remarks>
        internal static bool NeedsAnonymousAuthenticationStateProvider(ISoftwareFactoryExecutionContext executionContext)
        {
            return !executionContext.GetSettings().GetBlazor().RenderMode().IsInteractiveServer() &&
                   executionContext.InstalledModules.All(m => m.ModuleId != AuthenticationModuleId) &&
                   RoutesUseAuthorizeRouteView(executionContext);
        }

        private const string HttpClientsEnumContractTemplateId = "Intent.Blazor.HttpClients.EnumContract";

        /// <summary>
        /// Registers the two places an enum used by a screen can come from, in the order they must win. The first
        /// type source that resolves a type is the one used.
        /// </summary>
        /// <remarks>
        /// With Interactive Server the components are in the server project and call commands and queries
        /// directly, which take the Domain enum. With WebAssembly or Auto they are in the .Client project and call
        /// the API through Intent.Blazor.HttpClients, whose requests take the client's contract enum; resolving the
        /// Domain enum there doesn't compile (CS0266 against the contract) and drags Domain and Application project
        /// references into the WebAssembly client.
        /// </remarks>
        internal static void AddEnumTypeSources(IntentTemplateBase template)
        {
            if (template.ExecutionContext.GetSettings().GetBlazor().RenderMode().IsInteractiveServer())
            {
                template.AddTypeSource(TemplateRoles.Domain.Enum);
                template.AddTypeSource(HttpClientsEnumContractTemplateId);
            }
            else
            {
                template.AddTypeSource(HttpClientsEnumContractTemplateId);
                template.AddTypeSource(TemplateRoles.Domain.Enum);
            }
        }

        /// <summary>
        /// Whether <c>wwwroot/app.css</c> is actually generated for this application.
        /// </summary>
        /// <remarks>
        /// The single source of truth for the app.css condition. It is shared by the two content
        /// groups that ship the file (<c>NoSamplePages</c> for Interactive Server,
        /// <c>WasmNoSamplePages</c> for Interactive WebAssembly) and by AppRazorTemplate, which emits
        /// its &lt;link&gt;. Previously the link was unconditional while the file was gated, so every
        /// application with a component library installed - and every Interactive Auto application,
        /// which neither content group covers - 404'd on app.css on every page load.
        ///
        /// Keep the two in step through this method. If a content group's own condition changes,
        /// change it here.
        /// </remarks>
        internal static bool ShipsAppCss(IApplication application)
        {
            return !ComponentLibraryInstalled(application) && ShipsAppCssForRenderMode(application.GetSettings());
        }

        /// <inheritdoc cref="ShipsAppCss(IApplication)"/>
        internal static bool ShipsAppCss(ISoftwareFactoryExecutionContext executionContext)
        {
            return !executionContext.InstalledModules.Any(x => ComponentLibraryModuleIds.Contains(x.ModuleId)) &&
                ShipsAppCssForRenderMode(executionContext.Settings);
        }

        private static bool ShipsAppCssForRenderMode(IApplicationSettingsProvider settings)
        {
            var renderMode = settings.GetBlazor().RenderMode();

            // Interactive Auto is deliberately absent: no content group ships app.css for it.
            return renderMode.IsInteractiveServer() || renderMode.IsInteractiveWebAssembly();
        }
    }
}
