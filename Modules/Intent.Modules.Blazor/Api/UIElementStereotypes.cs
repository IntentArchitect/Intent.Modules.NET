using System.Collections.Generic;
using System.Linq;
using Intent.Blazor.Api;
using Intent.Modelers.UI.Api;

namespace Intent.Modules.Blazor.Api
{
    /// <summary>
    /// Reads this module's own stereotypes off a screen without caring which of the three screen types it is.
    /// <para>
    /// Module Builder generates a stereotype's typed accessors once per element type it targets, so
    /// <c>Render On Server</c> arrives as three unrelated extension methods — on
    /// <c>ComponentModel</c>, <c>PageModel</c> and <c>DialogModel</c> — with no common receiver. The Razor bases
    /// hold their model as <see cref="IUIElementModel"/>, which none of those overloads accepts, so the choice is
    /// made once here rather than at every call site.
    /// </para>
    /// <para>
    /// Targeting the stereotype by the <c>[UI Element]</c> trait instead (as Modelers.UI does for Secured and
    /// Unsecured) was tried first and produced no accessors at all, so the per-type overloads are what there is to work with.
    /// </para>
    /// </summary>
    public static class UIElementStereotypes
    {
        public static bool HasRenderOnServer(IUIElementModel model) => model switch
        {
            PageModel page => page.HasRenderOnServer(),
            DialogModel dialog => dialog.HasRenderOnServer(),
            ComponentModel component => component.HasRenderOnServer(),
            _ => false
        };

        // Secured and Unsecured are not read here. They are Modelers.UI's stereotypes, applicable to folders and
        // the package as well as the element, so the effective security is read with
        // IElement.GetSecurity() (Intent.Modelers.UI.Api.UISecurityExtensions), never off the element alone.
    }
}
