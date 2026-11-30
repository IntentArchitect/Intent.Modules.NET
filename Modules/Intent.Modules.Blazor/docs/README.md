---
uid: modules-dotnet.intent-blazor
---

# Intent.Blazor

Blazor is a modern web framework from Microsoft that enables you to build rich, interactive web UIs using C# instead of JavaScript. It runs on WebAssembly (Blazor WebAssembly) or on the server via SignalR (Blazor Server), allowing you to share code and libraries across your client and server.

This module generates the foundational Blazor configuration and functionality for your application. Additional modules, such as [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html), can then be used to realize the UI design as code.

## Default Home Page

The first time the modelled `Home` page is generated, this module seeds it with a styled landing page — a hero section and a set of quick-link tiles pointing at the Intent Architect documentation, tutorials and GitHub — along with a co-located `Home.razor.css` for its [scoped styles](https://learn.microsoft.com/aspnet/core/blazor/components/css-isolation). Both files are written **once off**: on every subsequent Software Factory run they are left exactly as you have edited them, and deleting a file regenerates the default.

This applies to all render modes (Interactive Server, Interactive WebAssembly and Interactive Auto). The page uses only the theme classes this module already ships (`ux-base.css` / `ux-components.css`), so it renders correctly in both light and dark mode.

> 💡 When a component-library module such as [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html) is installed, this module stands down and the component library seeds its own home page instead.

## Default Layout

The first time a modelled `Layout`'s `MainLayout.razor` is generated, this module composes it from that Layout's regions: `<MainLayoutHeader />` and `<MainLayoutSider />` are always referenced, and `<MainLayoutFooter />` is referenced when a Footer is modeled, wrapped in a `ux-app-shell` / `ux-app-content` shell that uses the theme classes this module already ships. The file is written **once off** — it is never regenerated, so you are free to restructure it afterwards. With the theme toggle enabled, its code-behind (`MainLayout.razor.cs`) is still generated: the `IsDarkMode` property the markup binds to, restoring the saved theme on first render, and `Dispose`, with the class implementing `IDisposable`. `IsDarkMode` is fully managed, so don't edit it.

> 💡 When a component-library module such as [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html) is installed, this module stands down and the component library composes `MainLayout.razor` with its own components instead.

## Component Operation Bodies

Each Component Operation on a Page, Dialog or Component becomes a method in the screen's code-behind (`.razor.cs`). Its signature always comes from the model. Its body is generated from the operation's actions in the User Interface designer, but only when **all** of it can be:

- every Call Service Operation has a **Map Invocation** mapping and calls a backend operation rather than a Modelers.UI 2.0 Proxy Operation (Intent.Blazor.HttpClients generates the Proxy's client and it is injected into the code-behind; the call to it is yours), and every Invocation is mapped;
- every route parameter of a page it navigates to has a value: from the Navigation's mapping, or from an operation parameter or a property of the screen with the same name;
- if the operation has a return type, the value is the result of a service call whose response is that type and isn't mapped elsewhere. An operation that shows a dialog can't return a value, because a cancelled dialog ends it early;
- every Show Dialog can be generated, which needs [Intent.Modules.Blazor.Components.MudBlazor](https://docs.intentarchitect.com/articles/modules-dotnet/intent-blazor-components-mudblazor/intent-blazor-components-mudblazor.html): the dialog is opened through MudBlazor's `IDialogService`. Without it, an operation that shows a dialog is left to you.

A page's query parameters and a dialog's inputs (its Bindable properties) are filled the same way: from the Navigation or Open Dialog mapping where Intent.Modelers.UI.Core is installed and one exists, else from an operation parameter or screen property with the same name. Unlike a route parameter, one with no value is simply left out, because these are often optional. `EditCustomer(customerId)` opening a dialog with a `CustomerId` input passes it, and so does `ViewOrders(customerId)` navigating to a page with a `CustomerId` query parameter.

Otherwise the body is left to you, or your AI agent: the method gets `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` and starts empty, or throws `NotImplementedException` when it returns a value so the application still compiles. Write the body from the operation's description in the model. The method is `async` when the operation calls a service or shows a dialog, so the body can await them.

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

The `Secured` stereotype can be used to secure specific UI elements or entire pages so that only users with the required `policy` or `roles` can access or view them.

The `Secured` stereotype can be applied to the following UI elements to restrict them for unauthorized users:

- **Component**
- **Auto Complete**
- **Button**
- **CheckBox**
- **Link**
- **Menu Item**
- **Radio Group**
- **Select**
- **Table**
- **Text Input**

This ensures that the element is not rendered if the user does not have the required permissions.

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
