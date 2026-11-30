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
    /// <c>Render On Server</c> and <c>Secured</c> each arrive as three unrelated extension methods — on
    /// <c>ComponentModel</c>, <c>PageModel</c> and <c>DialogModel</c> — with no common receiver. The Razor bases
    /// hold their model as <see cref="IUIElementModel"/>, which none of those overloads accepts, so the choice is
    /// made once here rather than at every call site.
    /// </para>
    /// <para>
    /// Targeting the stereotype by the <c>[UI Element]</c> trait instead (as Modelers.UI does for Secured) was
    /// tried first and produced no accessors at all, so the per-type overloads are what there is to work with.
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

        /// <summary>
        /// The Secured stereotype id, as Modelers.UI defines it. Needed because that module generates no plural
        /// accessor even though Secured allows multiple applications.
        /// </summary>
        public const string SecuredDefinitionId = "012f5173-6419-4006-a9a8-ab5c20b8a42e";

        /// <remarks>
        /// Secured is Modelers.UI's stereotype, not this module's, and 2.0 targets it at the <c>[UI Element]</c>
        /// trait — so it has one accessor taking <c>IHasStereotypes</c> and needs no per-type dispatch. This module
        /// still generates a stale <c>ComponentModelStereotypeExtensions.Secured</c> from when the stereotype
        /// targeted Component; that copy is not used here.
        /// </remarks>
        public static bool HasSecured(IUIElementModel model) => model.InternalElement.HasSecured();

        /// <summary>
        /// Every Secured stereotype applied to the element. Modelers.UI generates only the singular
        /// <c>GetSecured()</c>, which would silently drop the second and subsequent roles or policies.
        /// </summary>
        public static IReadOnlyCollection<UIStereotypeExtensions.Secured> GetSecureds(IUIElementModel model) =>
            model.InternalElement.Stereotypes
                .Where(stereotype => stereotype.DefinitionId == SecuredDefinitionId)
                .Select(stereotype => new UIStereotypeExtensions.Secured(stereotype))
                .ToList();
    }
}
