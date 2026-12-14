// Modelers.UI's trait interfaces (IUIElementModel, ...) live in Intent.Modules.Modelers.UI.Api, while the
// models that implement them live in Intent.Modelers.UI.Api. This module types its account-page content
// builders on RazorComponentTemplateBase<IUIElementModel>, the base Intent.Blazor's Page, Dialog and
// Component Razor templates share. See the "Consumers of the trait interfaces" invariant in
// Intent.Modules.Modelers.UI's CONTEXT.md.
global using Intent.Modules.Modelers.UI.Api;
