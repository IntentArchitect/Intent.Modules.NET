using Intent.Engine;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp;
using Intent.Modules.Common.Plugins;
using Intent.Plugins.FactoryExtensions;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.FactoryExtension", Version = "1.0")]

namespace Intent.Modules.Blazor.Components.MudBlazor.FactoryExtensions
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class MudBlazorComponentInstaller : FactoryExtensionBase
    {
        public override string Id => "Intent.Blazor.Components.MudBlazor.MudBlazorComponentInstaller";

        [IntentManaged(Mode.Ignore)]
        public override int Order => 0;

        protected override void OnBeforeTemplateRegistrations(IApplication application)
        {
            // No component builders are registered any more. Modelers.UI 2.0 moved the Component View tree
            // into Intent.Modelers.UI.Core, which is legacy and which neither Intent.Blazor nor this module
            // references, so nothing walks a view tree to invoke a builder — a screen's markup is authored by
            // the developer or AI from the intention context instead. The renderers that used to be registered
            // here were deleted with the ComponentRenderer folder; see this module's CONTEXT.md.
            //
            // The ConfigureRazorTagMatchingFor calls below are NOT part of that pipeline and stay: they tell
            // the Razor file builder how to recognise existing MudBlazor tags when reconciling a file, which
            // matters more now that the markup is hand-written rather than generated.

            application.ConfigureRazorTagMatchingFor("CardHeaderContent", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("CellTemplate", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("Columns", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("DialogActions", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("HeaderContent", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudAutocomplete", c => c.AllowMatchByAttributes("Label"));
            application.ConfigureRazorTagMatchingFor("MudButton", c => c.AllowMatchByAttributes("Href", "OnClick"));
            application.ConfigureRazorTagMatchingFor("MudCardActions", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudCardContent", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudCardHeader", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudDataGrid", c => c.AllowMatchByAttributes("@ref", "Items"));
            application.ConfigureRazorTagMatchingFor("MudDataGridPager", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudDatePicker", c => c.AllowMatchByAttributes("@bind-Date"));
            application.ConfigureRazorTagMatchingFor("MudDialogProvider", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudDrawer", c => c.AllowMatchByNameOnly()); // Although it seems possible to have more than one, I am guessing it's highly unusual.
            application.ConfigureRazorTagMatchingFor("MudGrid", c => c.AllowMatchByDescendant(["MudItem"]));
            application.ConfigureRazorTagMatchingFor("MudIconButton", c => c.AllowMatchByAttributes("Href"));
            application.ConfigureRazorTagMatchingFor("MudImage", c => c.AllowMatchByAttributes("Src"));
            application.ConfigureRazorTagMatchingFor("MudLayout", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudMainContent", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudMenu", c => c.AllowMatchByAttributes("Label"));
            application.ConfigureRazorTagMatchingFor("MudMenuItem", c => c.AllowMatchByAttributes("Href", "OnClick"));
            application.ConfigureRazorTagMatchingFor("MudNavGroup", c => c.AllowMatchByAttributes("href", "title"));
            application.ConfigureRazorTagMatchingFor("MudNavLink", c => c.AllowMatchByAttributes("href"));
            application.ConfigureRazorTagMatchingFor("MudNavMenu", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudPagination", c => c.AllowMatchByAttributes("@bind-Selected"));
            application.ConfigureRazorTagMatchingFor("MudPopoverProvider", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudRadioGroup", c => c.AllowMatchByAttributes("Label"));
            application.ConfigureRazorTagMatchingFor("MudSelect", c => c.AllowMatchByAttributes("Label"));
            application.ConfigureRazorTagMatchingFor("MudSnackbarProvider", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("MudThemeProvider", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("PagerContent", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("RowTemplate", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("TitleContent", c => c.AllowMatchByNameOnly());
            application.ConfigureRazorTagMatchingFor("ToolBarContent", c => c.AllowMatchByNameOnly());
        }
    }
}
