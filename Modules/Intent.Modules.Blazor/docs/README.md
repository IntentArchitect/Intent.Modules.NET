---
uid: modules-dotnet.intent-blazor
---

# Intent.Blazor

Blazor is a modern web framework from Microsoft that enables you to build rich, interactive web UIs using C# instead of JavaScript. It runs on WebAssembly (Blazor WebAssembly) or on the server via SignalR (Blazor Server), allowing you to share code and libraries across your client and server.

This module generates the foundational Blazor configuration and functionality for your application. Additional modules, such as [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html), can then be used to realize the UI design as code.

> ⚠️ **Upgrading from 2.x?** Version 3.0 is a breaking release built on Intent.Modelers.UI 2.0. Read [Upgrading to 3.0](#upgrading-to-30) before you update.

## Default Home Page

The first time the modelled `Home` page is generated, this module seeds it with a styled landing page — a hero section and a set of quick-link tiles pointing at the Intent Architect documentation, tutorials and GitHub — along with a co-located `Home.razor.css` for its [scoped styles](https://learn.microsoft.com/aspnet/core/blazor/components/css-isolation). Both files are written **once off**: on every subsequent Software Factory run they are left exactly as you have edited them, and deleting a file regenerates the default.

This applies to all render modes (Interactive Server, Interactive WebAssembly and Interactive Auto). The page uses only the theme classes this module already ships (`ux-base.css` / `ux-components.css`), so it renders correctly in both light and dark mode.

> 💡 When a component-library module such as [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html) is installed, this module stands down and the component library seeds its own home page instead.

## Default Layout

The first time a modelled `Layout`'s `MainLayout.razor` is generated, this module composes it from that Layout's regions: `<MainLayoutHeader />` and `<MainLayoutSider />` are always referenced, and `<MainLayoutFooter />` is referenced when the Layout has a Region named `Footer`, wrapped in a `ux-app-shell` / `ux-app-content` shell that uses the theme classes this module already ships. The file is written **once off** — it is never regenerated, so you are free to restructure it afterwards. With the theme toggle enabled, its code-behind (`MainLayout.razor.cs`) is still generated: the `IsDarkMode` property the markup binds to, restoring the saved theme on first render, and `Dispose`, with the class implementing `IDisposable`. `IsDarkMode` is fully managed, so don't edit it.

> 💡 When a component-library module such as [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html) is installed, this module stands down and the component library composes `MainLayout.razor` with its own components instead.

## Component Operation Bodies

Each Component Operation on a Page, Dialog or Component becomes a method in the screen's code-behind (`.razor.cs`). Its signature always comes from the model. Its body is generated from the operation's actions in the User Interface designer, but only when **all** of it can be:

- every Call Service Operation has a **Map Invocation** mapping and calls a backend operation rather than a Modelers.UI 2.0 Proxy Operation (Intent.Blazor.HttpClients generates the Proxy's client and it is injected into the code-behind; the call to it is yours), and every Invocation is mapped;
- every route parameter of a page it navigates to has a value: from the Navigation's mapping, or from an operation parameter or a property of the screen with the same name;
- if the operation has a return type, the value is the result of a service call whose response is that type and isn't mapped elsewhere. An operation that shows a dialog can't return a value, because a cancelled dialog ends it early;
- every Show Dialog can be generated, which needs [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html): the dialog is opened through MudBlazor's `IDialogService`. Without it, an operation that shows a dialog is left to you.

A page's query parameters and a dialog's inputs (its Bindable properties) are filled the same way: from the Navigation or Open Dialog mapping where Intent.Modelers.UI.Core is installed and one exists, else from an operation parameter or screen property with the same name. Unlike a route parameter, one with no value is simply left out, because these are often optional. `EditCustomer(customerId)` opening a dialog with a `CustomerId` input passes it, and so does `ViewOrders(customerId)` navigating to a page with a `CustomerId` query parameter.

Otherwise the body is left to you, or your AI agent: the method gets `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` and starts empty, or throws `NotImplementedException` when it returns a value so the application still compiles. Write the body from the operation's description in the model. The method is `async` when the operation calls a service or shows a dialog, so the body can await them.

### Async operations

A Component Operation's method is generated as `async Task` (or `async Task<T>` when it returns a value) when:

- its name ends in `Async`, for example `SaveAsync`;
- its generated body awaits, or its body is handed over to you and the operation calls a service or shows a dialog;
- the code-behind already declares the method `async`.

Otherwise it is a plain method (`void` when it returns nothing). To make a handler async, either rename the operation in the model so its name ends in `Async` (for example `OnLoginClicked` becomes `OnLoginClickedAsync`, so update the markup that calls it), or add `async` to the method in the code-behind and return `Task`, for example `private async Task OnLoginClicked()`. Either way it is generated `async Task` from then on.

Don't leave a handler `async void`. Blazor doesn't await it, so the screen isn't re-rendered when it finishes and its exceptions bypass the component. If a method is `async void`, the next Software Factory run makes it `async Task`.

Handing a body over is one-way. Adding the missing mappings later does not take it back. To have it generated again, remove the `[IntentManaged]` attribute and run the Software Factory.

The code-behind injects the services its generated bodies use. Some are injected even when the body is handed over to you, because the model says the body needs them: an operation that models a navigation gets `NavigationManager`, and one that calls a Proxy Operation gets the Proxy's client. A service the model no longer implies is removed. Intent.Modules.Blazor.Components.MudBlazor's `Snackbar`, which the model doesn't imply, is kept while a method body you own (`Body = Mode.Ignore` or `[IntentIgnoreBody]`) still uses it, so bodies written against 1.x keep compiling after an upgrade.

## Route and Query Parameters

A Page's Route uses plain `{param}` placeholders in the User Interface designer, and its route and query parameters can be of any type, because the designer isn't specific to Blazor. This module adapts them to what Blazor can bind:

- A route parameter typed `guid`, `int`, `long`, `bool`, `datetime`, `decimal`, `double` or `float` gets the matching constraint in `@page`, so `/orders/{id}` is emitted as `/orders/{id:guid}`. A placeholder that already has a constraint is left as written.
- An enum route or query parameter binds a string, and the modelled property reads and writes the enum through it. For a query parameter `Status`, the code-behind gets `StatusQuery` (bound to `?Status=`) and `Status` (the enum). The URL accepts the name in any case or the number, and unrecognised text reads as null.
- A query parameter of any other type Blazor can't bind, such as a Contract, is reported as an error on the property. Use a basic type, an enum, or one query parameter per field.

Navigation methods build the query string with `NavigationManager.GetUriWithQueryParameters`, so a null value is left out and an enum is sent by name.

## Use Custom Stylesheets

By default, this module ships `ux-tokens.css`, `ux-base.css` and `ux-components.css` - a token/utility-class theme system - and links them into `App.razor`, along with MudBlazor's `ux-mudblazor.css` when [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html) is installed.

The **Use Custom Stylesheets** module setting (off by default) is for applications whose styling doesn't build on this system. When enabled, none of those stylesheets are generated and their `<link>` tags are removed from `App.razor`. Everything else — page structure, the theme toggle, MudBlazor's layout components — is unaffected, since none of those are CSS; the application simply renders unstyled by the default theme until your own stylesheets take over.

> 💡 AI skills bundled with this module (and with `Intent.Modules.Blazor.Components.MudBlazor`) still assume the default `ux-*` classes exist and instruct the AI to style pages using them. If you enable **Use Custom Stylesheets** and also use those skills, you will need to adjust their guidance yourself.

## Prerendering

The **Prerendering** module setting controls whether the server renders each page's initial HTML before the interactive runtime takes over. It applies to **all three render modes** — Interactive Server, Interactive WebAssembly and Interactive Auto — and is **off by default**.

When it is off, `App.razor` emits the page's render mode with `prerender: false`:

```csharp
protected IComponentRenderMode? GetRenderModeForPage()
{
    return new InteractiveWebAssemblyRenderMode(prerender: false);
}
```

When it is on, the render mode is emitted with prerendering left at its framework default.

> ⚠️ Prerendering runs your pages **on the server**. Any data a page loads during prerender is therefore fetched by the server rather than by the browser, using whatever credentials the server has for that user — so a page that calls an authenticated API is making that call server-side. If you turn prerendering on for an application that uses [Intent.Modules.Blazor.Authentication](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-authentication/intent-blazor-authentication.html), make sure that module is up to date: it supplies the per-request server-side authorization handler that makes those calls safe.

## AI Skill Samples

Each bundled AI skill (e.g. `blazor-dialog-adding-entity`) ships a `SKILL.md` and one or more sample files (e.g. `add-entity-dialog-sample.razor`) into your application's `.agents/skills/<skill-name>/` folder. The sample files are regenerated on every Software Factory run **until the skill's own `SKILL.md` has been hand-edited** — once you customize a skill's instructions, its sample files are left untouched too, on the assumption you have taken over maintenance of the whole skill.

## Securing Pages and UI Elements

Apply the `Secured` stereotype to a **Page**, **Dialog** or **Component**, to a **folder** of the User Interface package, or to the package itself, so that only users with the required `policy` or `roles` can open or see it. Apply `Unsecured` where something must stay open to everyone, such as a login page in a Secured package. An element's effective security is read outwards from the element through its folders to the package, as Intent.Modelers.UI defines it (see its "Securing elements" documentation):

- Every `Secured` found on the way is a requirement, and **all** of them must be met. Within one `Secured`, any one of its roles is enough, and its policy must be met as well when it has one.
- The first `Unsecured` found stops the walk, so nothing further out applies.
- `Secured` and `Unsecured` on the same element, folder or package is an error.

Each screen's `.razor` file gets the directives for its effective security, kept in step with the model on every run:

| Effective security | Directive |
| --- | --- |
| Secured | One `@attribute [Authorize(...)]` per requirement, carrying its `Policy` and `Roles` (several roles are a single comma-separated list). ASP.NET Core requires every `[Authorize]` attribute to be met |
| Unsecured | `@attribute [AllowAnonymous]` |
| Neither anywhere | Nothing |

Changing the model removes a directive that no longer applies, including a hand-written `@attribute [Authorize]` or `@attribute [AllowAnonymous]` line on its own line. A directive that shares its line with other attributes, such as `[Authorize, StreamRendering]`, is left alone. A link to a Secured page in the layout's menu is described to the AI as needing authorization, with every requirement, and a link to an Unsecured page as public.

Blazor enforces `[Authorize]` when it routes, so it protects **Pages**. On a Layout, Dialog or Component it is harmless but does not stop anything from rendering. A Secured folder or package secures every Page inside it without a stereotype on each page.

To secure part of a screen, such as a button, use `<AuthorizeView>` in its markup. Since 3.0 the markup is yours rather than modelled, and the controls that could carry `Secured` in 2.x (Button, Link, Table and the rest) no longer exist.

You can apply multiple `Secured` stereotypes to an element if multiple `policies` are required, or use a single `Secured` stereotype to specify multiple `roles`.

### AuthenticationStateProvider Configuration

For authorization to work correctly, an `AuthenticationStateProvider` implementation _must_ be registered with the DI container. Without this, your application’s navigation and authorization checks will not function properly.

The implementation you register should be based on your specific user authentication method. However, below are examples for development purposes, simulating a **non-authenticated user** and an **always-authenticated user**.

### Non-Authenticated User

The following `AuthenticationStateProvider` implementation simulates an unauthorized user visiting the website.

Create this class in the `.Client` project (for example under `Common/Auth/`):

```csharp
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace Blazor.Sample.Client.Common.Auth;

public class NeverAuthenticatedAuthStateProvider : AuthenticationStateProvider
{
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity());
        return Task.FromResult(new AuthenticationState(user));
    }
}
```

Then register it with DI. In Program.cs of the client project:

```csharp
.
.
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddClientServices(builder.Configuration);
// IntentIgnore
builder.Services.AddScoped<AuthenticationStateProvider, NeverAuthenticatedAuthStateProvider>();
builder.Services.AddAuthorizationCore();
.
.
```

### Always-Authenticated User

The following `AuthenticationStateProvider` implementation simulates an always-authorized user visiting the website.

Create this class in the .Client project (for example under Common/Auth/):

```csharp
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace Blazor.Sample.Client.Common.Auth;

public class AlwaysAuthenticatedAuthStateProvider : AuthenticationStateProvider
{
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
                var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, "Test User"),
            new Claim(ClaimTypes.Email, "testuser@intentarchitect.com"),
            new Claim(ClaimTypes.Role, "Admin")
        }, "FakeAuthentication");

        var user = new ClaimsPrincipal(identity);
        return Task.FromResult(new AuthenticationState(user));
    }
}
```

Finally, register this provider in `Program.cs` of the client project.

> 💡 Only the `// IntentIgnore` comment and the line directly below it need to be added — all other lines will be generated automatically.

```csharp
.
.
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddClientServices(builder.Configuration);
// IntentIgnore
builder.Services.AddScoped<AuthenticationStateProvider, AlwaysAuthenticatedAuthStateProvider>();
builder.Services.AddAuthorizationCore();
.
.
```

## Upgrading to 3.0

Version 3.0 is built on Intent.Modelers.UI 2.0. In that version a screen is its own **Page**, **Dialog** or **Component** element, not a Component carrying a stereotype, and the Component View tree is gone. It requires Intent Architect 5.1.0 or later. Intent.Modelers.UI's own documentation ("Upgrading from 1.x") describes everything the designer converts. This section covers what the upgrade means for a Blazor application.

### Before you upgrade

- **Commit your application.** The upgrade rewrites designer metadata and generated code, and some of the steps below restore files from source control.
- **Check that Intent.Modelers.UI.Core is installed.** Every application with Intent.Blazor.Components.MudBlazor 2.1 has it. Upgrading an application without it is not supported. The layout that 2.x applications start with carries a View Binding mapping that only Intent.Modelers.UI.Core defines. Without it, that mapping has no definition after the upgrade, and every designer edit touching the layout fails with "AdvancedMappingModelManager cannot be initialized without settings".

### Update the modules

Update Intent.Blazor to 3.0. It requires Intent.Modelers.UI 2.0, and installing that moves the modules built for 1.x to their 2.0 versions in the same install:

| Module | Version |
| --- | --- |
| Intent.Blazor.Components.MudBlazor | 3.0 |
| Intent.Blazor.Authentication | 3.0 |
| Intent.Blazor.FluentValidation | 2.0 |
| Intent.Modelers.UI.Core | 2.0 |

Intent.Blazor.HttpClients is not moved for you. Update it to 5.0 yourself.

### Check the converted model

Intent.Modelers.UI converts the model when it updates. Pages and dialogs keep their ids, Route and Title, so their generated files keep their names and locations. Two things matter to this module:

- **Layout regions are now chosen by name.** The 1.x Layout Header, Sider, Body, Footer and Profile Menu become Regions and keep their names. This module generates a region's files only for a Region on a Layout named `Header`, `Sider`, `Body`, `Footer` or `Profile` (case is ignored). If you rename one, its files are no longer generated, and the next Software Factory run removes them. Keep these names.
- **Remove what the designer leaves behind:** Component Views and their controls, the view mappings that bound them, and any operations on a Model Definition (now a Contract). A Contract generates its properties only, so its constructors and operations are no longer generated either way.

### Expect these changes in the generated code

- **Markup is yours.** A screen's `.razor` markup is no longer rendered from a Component View. Existing `.razor` files are kept, apart from their `@page`, `<PageTitle>`, `@attribute [Authorize]` and `@attribute [AllowAnonymous]` lines, which still follow the model. New screens get a starting file to write the markup in.
- **Code the 2.x component library generated from the view tree is removed.** Form references and their `Validate()` checks, busy flags, grid data loaders and the dialog instance parameter are no longer generated (a handler that was `async Task` stays `async Task`, see [Async operations](#async-operations)). The first Software Factory run removes them while the markup that uses them stays, so the application stops compiling. To keep them, follow "Upgrading to 3.0" in the [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html) documentation.
- **Some operation bodies are handed over to you.** A Component Operation's body is now generated only when all of it can be (see [Component Operation Bodies](#component-operation-bodies)). Otherwise it gets `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` and starts empty, or throws `NotImplementedException` when it returns a value. Look for these after the first run and write their bodies from the model. Bodies you already own are kept, and so are the `NavigationManager` and `Snackbar` they use.
- **Some members are rewritten.** An enum route or query parameter's property is replaced by a string-bound `...Query` property and an enum property that reads it (see [Route and Query Parameters](#route-and-query-parameters)). With the theme toggle enabled, the layout's `IsDarkMode` is rewritten and its code-behind now implements `IDisposable`. A typed route parameter gets its constraint in `@page`.

Then build the application, fix what the first run removed, and run the Software Factory again. Once you have restored and written that code, the run should report no changes.
