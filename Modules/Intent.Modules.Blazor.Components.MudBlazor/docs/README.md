---
uid: modules-dotnet.intent-blazor-components-mudblazor
---

# Intent.Blazor.Components.MudBlazor

MudBlazor is a modern, open-source UI component library for Blazor that follows Material Design principles, providing a rich set of customizable components for building sleek and responsive web applications. It simplifies Blazor development by offering built-in theming, form validation, and a wide range of ready-to-use components like tables, dialogs, and charts.

This module enables you to realize your UI design using MudBlazor.

For more information on MudBlazor, refer to the official [documentation](https://mudblazor.com/docs/overview).

## Webinar - Blazor Frontend Automation

In this [webinar](https://intentarchitect.com/#/redirect/?category=resources&subCategory=frontendwebinar), we'll explore how we can automate and continuously manage these patterns in Blazor & MudBlazor, dramatically accelerating our .NET development!

## Sample Application

We also have a technology sample available, which you can download and try out from our GitHub repository [here](https://github.com/IntentArchitect/Intent.Samples.MudBlazor.git).

## Upgrading to 3.0

Version 3.0 no longer builds screens from a Component View tree. Each screen's `.razor` markup is created once and then belongs to you (or your AI agent, guided by this module's skills), and is preserved on every later run. The code-behind (`.razor.cs`) is still generated from the model.

In 2.x, the view-tree builders also wrote code-behind members the markup relies on, such as:

- `private MudForm _form;`, and the `_form.Validate()` check at the start of a form's submit handler
- busy flags such as `_onSaveClickedProcessing`, set and cleared around a button's handler
- `LoadDataGridData`, for a server-paged grid's `ServerData`
- `SearchText = value;` in a search box's handler
- `[CascadingParameter] public IMudDialogInstance Dialog { get; set; }` on a dialog
- the two-argument method behind an autocomplete's `SearchFunc`

A submit handler's `async Task` signature is kept: Intent.Blazor keeps a method `async Task` when the code-behind already declares it `async`. To make another handler async, see "Async operations" in the [Intent.Blazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor/intent-blazor.html) documentation.

3.0 no longer generates these, so **the first Software Factory run after upgrading removes them** while the markup that uses them stays, and the application stops compiling. (Injected services are not affected: `NavigationManager` is injected wherever an operation models a navigation, and `Snackbar` is kept while a method body you own, marked `Body = Mode.Ignore`, still uses it.) To keep them:

1. Commit your application, then update the modules.
2. Run the Software Factory and apply its changes.
3. Restore the affected `.razor.cs` files from source control (for example, `git restore <files>`). Restore only files whose changes are removals like those above; keep any other changes.
4. Run the Software Factory again. Code you restored after a run is treated as yours and is kept from now on.
5. If that run changes a method's signature back (for example an autocomplete's `SearchFunc` method back to one argument), add `Signature = Mode.Ignore` to the method's `[IntentManaged]` attribute and run again. Keep `Body = Mode.Ignore` if the attribute has it, for example `[IntentManaged(Mode.Fully, Body = Mode.Ignore, Signature = Mode.Ignore)]`: without it the body is merged again, and the next run adds the generated body to yours. If the method has no attribute, add `[IntentManaged(Mode.Merge, Signature = Mode.Ignore)]`. The run should then report no changes.

Whether step 2 removes this code depends on the machine: the Software Factory knows what it generated from the application's local `.intent` folder, which is not source-controlled. On a fresh clone the members are kept, but the signature changes still happen.

The Appearance, Behaviours, Icon and Interaction stereotypes and the Data Grid, Spacer and UserMenu components have been removed with the view tree, and this module no longer installs Intent.Modelers.UI.Core. Applications that already have it keep it.

## The Home Page

This module seeds the modelled `Home` page with a MudBlazor-styled landing page — a hero section and a three-tile bento grid — together with its scoped `Home.razor.css`.

This is a **once-off seed, not managed output**. Both files are written only when they do not already exist, so from the first generation onwards the Home page is yours:

- Your edits to `Home.razor` are preserved on every later run. Only the `@page` route and `<PageTitle>` refresh from the page's `Page` stereotype in the User Interface designer.
- To get the default back, delete `Home.razor` (or `Home.razor.css`) and re-run the Software Factory.

Applications with no component library installed get the plain-HTML equivalent from `Intent.Blazor` instead; this module's version takes over whenever it is installed.

## AI Skill Samples

Each bundled AI skill (e.g. `mudblazor-dialog-adding-entity`) ships a `SKILL.md` and one or more sample files into your application's `.agents/skills/<skill-name>/` folder. The sample files are regenerated on every Software Factory run **until the skill's own `SKILL.md` has been hand-edited** — once you customize a skill's instructions, its sample files are left untouched too, on the assumption you have taken over maintenance of the whole skill.

## Use Custom Stylesheets

This module ships an additional `ux-mudblazor.css` stylesheet on top of the token/utility-class theme from [Intent.Blazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor/intent-blazor.html), linked into `App.razor` right after `ux-components.css`.

`Intent.Blazor`'s **Use Custom Stylesheets** module setting (off by default) also covers this module: when enabled, `ux-mudblazor.css` is no longer generated and its `<link>` tag is removed, for applications that supply their own stylesheets instead of building on the default theme system.

## Tips for Styling Your MudBlazor Application

### Customize Your Site Colors and Fonts

You can set up a custom `MudTheme` to customize your site's color palette and typography.

#### In `MainLayout.razor`

1. Add a `Theme` attribute to the `MudThemeProvider`.
2. Set the `Theme` attribute to your backing field for the theme.

```razor
@inherits LayoutComponentBase

<!-- Specify the backing field for your theme -->
<MudThemeProvider Theme="_mySiteTheme" />

<MudPopoverProvider />
```

#### In `MainLayout.razor.cs`

1. Add a private field `_mySiteTheme` of type `MudTheme`.
2. Configure the theme according to your preferences.
3. Add an `[IntentMerge]` attribute to the `MainLayout` class so that Intent Architect preserves your customizations.

```csharp
[IntentMerge]
public partial class MainLayout
{
    private MudTheme _mySiteTheme = new MudTheme
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#ADD8E6", // Light Blue
            Secondary = "#1B2550", // Dark Blue
            Background = "#F4F6F9", // Light grayish background
            Surface = "#FFFFFF", // White content area
            AppbarBackground = "#1976D2", // Match primary
            DrawerBackground = "#F4F6F9", // Darker blue for sidebar
            TextPrimary = "#212121",
            TextSecondary = "#757575"
        }
        /*
        You may also want to configure the following properties:
        - PaletteDark
        - Typography
        */
    };
}
```

### Flexible Layouts Using the `Layout` Stereotype

MudBlazor's layout system is based on CSS flexbox and grid principles, leveraging Bootstrap-style breakpoints to create responsive designs.

A common way to layout components in MudBlazor is by using a `MudGrid` with `MudItem`s, as shown below:

```razor
<MudGrid>
    <MudItem xs="12">
        <MudCard>Item 1</MudCard>
    </MudItem>
    <MudItem xs="12" md="6">
        <MudCard>Item 2</MudCard>
    </MudItem>
    <MudItem xs="12" md="6">
        <MudCard>Item 3</MudCard>
    </MudItem>
</MudGrid>
```

To achieve this using the `User Interface Designer`, model it as follows:

1. Add three `Card` components.
2. Apply the `Layout` stereotype to the `Card` components.
3. Configure the stereotypes accordingly.

![Using Layout Stereotypes](images/using-layout-stereotypes.png)

For more details on MudBlazor layouts, refer to the official [documentation](https://mudblazor.com/components/grid#basic-grid).
