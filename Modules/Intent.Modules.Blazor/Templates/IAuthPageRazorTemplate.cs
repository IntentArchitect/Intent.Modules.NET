using Intent.Modelers.UI.Api;

namespace Intent.Modules.Blazor.Templates;

/// <summary>
/// Exposes what an authentication-page default-content factory extension needs generically from
/// either a Client (<c>RazorComponentTemplate</c>) or Server (<c>RazorServerComponentTemplate</c>)
/// Razor page template.
/// </summary>
public interface IAuthPageRazorTemplate
{
    /// <remarks>
    /// <see cref="IUIElementModel"/>, not a concrete screen type: the Client and Server Razor bases that
    /// implement this serve plain Components and Dialogs as well as Pages, so the shared type is the marker
    /// interface all three implement. Callers wanting page specifics should test for <c>PageModel</c>.
    /// </remarks>
    IUIElementModel Model { get; }

    string? DefaultContentOverride { get; set; }
}
