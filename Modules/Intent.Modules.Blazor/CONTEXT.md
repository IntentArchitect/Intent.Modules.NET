# CONTEXT — Intent.Modules.Blazor

## Decision: Blazor's parameter-binding limits are handled here, not in the designer (2026-11-27)

The User Interface designer is framework-agnostic: a Page's Route uses plain `{param}` placeholders, and a route or query parameter may be any type, including an enum (normal in Vue, React or Angular). Blazor can't bind all of that, and BlazorV3Test showed what happens: `/products/{id}` with a `Guid Id` threw *"Unable to cast 'System.String' to 'System.Guid'"*, and a `[SupplyParameterFromQuery] OrderStatus?` threw on every load of the page, query string or not. So `Api/BlazorParameterBinding` adapts the model to Blazor; a designer rule forbidding enum query parameters was rejected because it would restrict every other stack.

- **Route constraints** come from the route parameter property's type (Intent Common Types name → `guid`, `int`, `long`, `bool`, `datetime`, `decimal`, `double`, `float`). A placeholder that already has a constraint is left alone, so models written with `{id:guid}` are unaffected. Both `@page` paths use `GetBlazorRoute`: the initial file and the refresh of an existing file's `@page` line.
- **Enum parameters bind a string** (`StatusQuery`, bound with `Name = "Status"` so the URL is unchanged; `StatusRouteValue` for a route parameter, with the placeholder renamed to match, since placeholder names never appear in URLs). The modelled property is a get/set over it, so code keeps the modelled name and type. Rejected: binding `int?` (unreadable URLs) and parsing in a generated `OnParametersSet` (collides with the lifecycle method the AI writes, and goes stale when code sets the property).
- **Other query types Blazor can't bind** (a Contract or DTO) are an `ElementException` on the property. Note that `[SupplyParameterFromQuery]` only binds arrays for multi-valued parameters, and this module emits collections as `List<T>`; a collection query parameter is not yet handled.
- **The typed enum property is `[IntentManaged(Mode.Fully)]`**, unlike the rest of the Merge-mode code-behind. Without it, regenerating an existing page kept the old `OrderStatus? Status { get; set; }` auto-property beside the new `StatusQuery`: it compiled, but `Status` never got a value and the filter silently did nothing. Found on the first upgrade run in BlazorV3Test; a fresh file never shows it.
- **Verified in BlazorV3Test (Interactive Server, 2026-11-27):**
  - `/orders` loads, with and without a query string;
  - `?Status=Pending` selects Pending, and `?Status=nonsense` falls back to all statuses;
  - `/products/{guid}` and `/orders/{guid}` open;
  - Place Order lands on the order's details page;
  - Back goes to a clean `/orders`, and the customer's Orders button goes to `orders?CustomerId=…`, which confirms `GetUriWithQueryParameters` accepts the relative path.
- **Which enum a screen's property resolves to depends on where the screen runs** (2026-11-27). The Page, Dialog and Component code-behinds take the enum through `TemplateHelper.AddEnumTypeSources`: Domain enum first for Interactive Server (commands and queries take it), the HttpClients contract enum first for WebAssembly and Auto, where the screens live in `.Client` and call the API through HttpClients. Registering the Domain enum first everywhere broke every WebAssembly app with an enum query parameter (CS0266, plus Domain and Application project references pulled into the client) — found by the E2E matrix, E03.
- **Navigation** builds query strings with `NavigationManager.GetUriWithQueryParameters`, which omits nulls; an enum is passed as `((object?)value)?.ToString()` because `GetUriWithQueryParameters` doesn't accept enums either, and boxing first is right whether or not the value is nullable.

## Decision: an operation's body is generated whole or handed over, never partly (2026-11-27)

`RazorFileExtensions.AddCodeBlockMembers` builds each Component Operation's body from its actions, and each action from its mapping. Before this, an action that couldn't be generated was dropped and the rest emitted. That gave bodies that did part of what the model said (an unmapped Call Service simply vanished) or didn't compile (no `return` for a return type; `NavigateTo($"orders/{id}")` with no `id` in scope). Neither could be fixed in place: the Blazor AI instructions tell the AI not to change the internals of generated methods that call services or navigate, and the developer's fix would be merged against regenerated statements.

So the body is now generated only when every action can be, and the returned value is known. Otherwise `HandOverBody` empties it and marks it `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]`. It starts empty, or throwing `NotImplementedException` for a non-void operation so the app still compiles. The signature stays managed, so it is made `async` up front for anything that calls a service or shows a dialog: a hand-written body can't change it. The operation's comment is the specification the AI writes from.

The rules are deliberately strict:
- **Returned value:** only the result of a Call Service whose response type matches the return type (element and collection-ness) and has no Map Response. A ScopedExecutor call (a traditional service) can't supply it, because its result stays inside the lambda. Show Dialog can't appear in a value-returning body, because a cancelled dialog ends it with a bare `return;`.
- **Route parameters:** from the Navigation Mapping, else an operation parameter or screen property with the same name, ignoring case. `orderId` for `{id}` was rejected: a wrong guess compiles and navigates to the wrong place.
- **Query parameters and dialog inputs:** filled from the Navigation or Open Dialog mapping, else by the same exact-name match. Unlike a route parameter, one with no value is left out rather than handing the body over: these are usually optional, and `ViewOrders` passing `CustomerId` but not `Status` is normal. Both mappings still live in Intent.Modelers.UI.Core, so without it name matching is the only source. Moving them into Modelers.UI was rejected for now; it would mean another set of mappable trees moved, for what matching by name already covers.
- **Call to a Proxy Operation:** hands over, but still injects the Proxy's client (2026-11-27, E2E finding F26), so the AI isn't left to write an injection the next run would reclaim. The client is resolved with `TryGetTemplate` by Intent.Blazor.HttpClients' role `Blazor.HttpClient.ServiceContract` and the Proxy's id, so this module takes no reference to HttpClients, and without it installed nothing is injected.
- **Unmapped Invocation:** hands over rather than failing the run with an ElementException as before, because one AI-modelled screen shouldn't block generation of every other screen.
- **Show Dialog without MudBlazor:** hands over (2026-11-27). The Show Dialog statements are MudBlazor's API (`IDialogService`, `DialogParameters`, `DialogOptions`), and before this every app without MudBlazor got them and failed to build (found by the E2E matrix's no-library apps). The gate is `TemplateHelper.MudBlazorInstalled`, MudBlazor by id, deliberately not `ComponentLibraryInstalled`: a future library on that list would not provide MudBlazor's dialog API either. The `TODO` to move this into MudBlazor as an injectable strategy still stands; when that happens, a library without a strategy should keep handing over.

Rejected: an empty body without `Body = Mode.Ignore`. The code-behind is `Mode.Merge`, which would keep hand-written statements, but a value-returning body wouldn't compile until written. Adding the mappings later would also merge generated statements into the hand-written ones, so an action would run twice. The hand-over is therefore one-way until the attribute is removed, and the README says so.

MudBlazor's `SnackbarInstaller` no longer wraps value-returning operations in its try/catch. A swallowed exception leaves nothing to return (CS0161), and the caller using the value is the one that can handle failure.

**An injection the model implies is made from the model; one it doesn't is only kept for legacy code (2026-11-28, upgrade-path finding F29, developer decision).** Injected properties used to follow the generated statements, and the Merge-mode code-behind drops one an earlier run generated once nothing asks for it. Hand-over and MudBlazor's unwrapped operations mean 3.0 generates fewer of the statements 1.x did, so an upgraded screen's hand-written bodies lost `NavigationManager` and `Snackbar`, and every upgraded app stopped compiling. Two rules now apply:
- **Model-implied:** a modelled Navigation injects `NavigationManager` before the route is resolved, so a handed-over body still has it, as a handed-over Proxy call still gets its client (F26). 1.x effectively did the same, because it always emitted the navigation statement, broken or not. An unmapped Call Service still hands over without injecting its client; 1.x didn't inject one either, so no upgrade depends on it.
- **Legacy-compatibility layer:** `RazorFileExtensions.ProtectedBodiesReference(block, memberName)` reads the code-behind's existing file and reports whether a `Body = Mode.Ignore` / `[IntentIgnoreBody]` body names the member. MudBlazor's `SnackbarInstaller` uses it for `Snackbar`, which the model doesn't imply: 3.0 injects it only for the try/catch it generates, and an AI or developer writing a body adds it themselves (Merge keeps a member Intent never generated). The layer only stops an earlier run's injection from being deleted under code that uses it, and stops emitting it once that code no longer names it. It is a text match on the name, so a same-named local keeps it too, which is harmless.

Rejected: the file scan for `NavigationManager` too (the model already says the body navigates); options for the legacy layer such as a template-version check on 1.0-generated files, a migration-set setting reinstating 1.x's Snackbar on every awaited operation, re-adding every `[Inject]` found in the file, and documentation alone (every upgrade broke until files were restored by hand).

**An operation whose existing method is `async` stays `async Task` (2026-12-14, found in the release review, developer decision).** An operation is otherwise made async only when its name ends in `Async`, its generated body awaits, or a handed-over body calls a service or shows a dialog. MudBlazor 2.x's builders generated submit handlers such as `OnLoginClicked` as `async Task` with an awaiting body. 3.0 regenerated them as `void`, and the weaver kept the `async` modifier and the body, leaving `async void`. That compiles, unlike the other code-behind removals the upgrade notes promise will fail the build, so nothing prompted the developer to act. Blazor doesn't await an `async void` handler: the screen isn't re-rendered when it finishes, and its exceptions bypass the component. `RazorFileExtensions.ExistingMethodIsAsync(block, methodName)` reads the existing file, like `ProtectedBodiesReference`, and `AddCodeBlockMembers` makes the method async when the file already declares it `async`. That also repairs an `async void` an earlier 3.0 run left behind. It is a text match on a declaration of that name, so an `async` overload of the same name keeps the operation async too, which is harmless. The README's "Async operations" section tells developers how to make a handler async on purpose: end the operation's name in `Async`, or declare the method `async Task`.

Rejected: always making a `void` operation `async Task`, because every new handler without an `await` would get CS1998; and documentation alone, because an `async void` handler compiles, so nothing would send the developer to read it.

## Decision: markup is authored, not rendered from a view tree; the layout's plain shell is a last-resort fallback (2026-11-26)

Modelers.UI 2.0 moved the Component View tree and Display Component into Intent.Modelers.UI.Core, which is legacy and which this module does not reference. So the Razor component templates no longer pass `Model.View` to `ComponentBuilderProvider.BuildComponent`, and the default Display Component builder is gone. A screen's `.razor` is seeded once (`@page`, `<PageTitle>`, `@attribute [Authorize]`, or a placeholder) and then owned by the developer or AI, from the intention context `DefineRazorConfig` attaches.

The **layout** is the exception: it still needs a working shell on first creation. `RazorLayoutTemplate` writes a plain `ux-app-shell` div holding the Header, Sider and Footer region tags and `@Body`, but **only in an `AfterBuild`, and only when no HTML element exists by then**. Because a Razor file runs `Configure`, then every `OnBuild`, then every `AfterBuild`, a component library that writes its own shell in an `OnBuild` (MudBlazor does, in `MudBlazorInstaller.UpdateLayoutRazorFiles`) always wins, and the fallback steps aside.

Do not gate that fallback on `TemplateHelper.ComponentLibraryInstalled`. That check is right for `app.css` and the Home seed, where the worst case is something cosmetic missing. Here it would leave any app where a listed library is installed but writes no shell (a library added to the list before it writes one, or an `OnBuild` that bails out) with a MainLayout that has no `@Body`, and no page would render.

## Decision: component libraries are recognised by module id (2026-11-26)

`TemplateHelper.ComponentLibraryInstalled` decides whether this module stands down from the Home page seed and from shipping `app.css` (and its `<link>`). It used to test for `Intent.Modelers.UI.Core`, on the basis that every component library installed it. That stopped being true when Intent.Blazor.Components.MudBlazor 3.0 dropped its UI.Core dependency — UI.Core is legacy, holding only the view-tree concepts nothing generates from any more — so the check now lists the component-library module ids it knows (`ComponentLibraryModuleIds`, today only MudBlazor).

The trade-off is deliberate: this module has to know every library by name, so **a new component library must be added to that list**, or Intent.Blazor will also seed Home and ship `app.css` beside it. Rejected: a marker the library sets for itself (an application setting or metadata key). It keeps this module ignorant of library names, but it is one more cross-module contract to keep in step, for a list with one entry.

Existing applications that still have UI.Core installed keep it — a module's dependency going away never uninstalls anything — but it no longer affects this check.

The theme toggle's code-behind (`RazorLayoutTemplate.AddThemeToggleMembers`) lives here for the same reason: `ThemeServiceTemplate` and `EnableThemeToggle` are this module's. It used to be emitted by MudBlazor's Layout builder. Type lookups for it must go through `code.File.Template`, the code-behind's own template, not the layout template — the first version used the layout's, compiled cleanly, and generated a code-behind with no `using` directives.

Its cascading `HttpContext` and cookie read are emitted only for Interactive Server (2026-11-27). With WebAssembly or Auto the layout is generated into the `.Client` project, whose Blazor WebAssembly SDK has no `Microsoft.AspNetCore.Http`, and every such app failed to build (found by the E2E matrix, E03). The gate is the render-mode setting, the module's existing signal for which project holds the components, not the target project's SDK.

`IsDarkMode` is `[IntentManaged(Mode.Fully)]` (2026-11-28, upgrade-path finding F32), for the same reason as the enum query property above: under the file's `Mode.Merge` an existing member keeps its body. An upgraded 1.x Standalone + MudBlazor layout kept `IsDarkMode => HttpContext is not null ? … : _themeService.IsDark` while the `HttpContext` property it reads was removed, and didn't compile. The code-behind class implements `IDisposable` (F30): `Dispose` unsubscribes from `ThemeService.OnChange`, but without the interface Blazor never calls it. The interface goes on the code-behind rather than as `@implements` in the markup, because the markup is written once and an existing layout would never get it.

For the same reason `ThemeServiceTemplate` registers `ThemeService` in the client `Program` for every render mode except Interactive Server, and in the server startup always, because the server prerenders the layout (2026-11-27). It used to test `IsInteractiveWebAssembly()` only, so under Auto the layout injected a service the WebAssembly host never registered, and every page failed to render once the runtime had downloaded (E2E matrix, E05). The `Tests/Blazor.InteractiveAuto*` apps had the gap too; they are only generated, never run. Anything the layout or a component injects needs a registration in both hosts under Auto.

## Decision: a WebAssembly host without Blazor.Authentication gets an anonymous `AuthenticationStateProvider` (2026-11-27)

`RoutesRazorTemplate` emits `AuthorizeRouteView` when any UI element is `Secured` or Intent.Blazor.Authentication is installed (`TemplateHelper.RoutesUseAuthorizeRouteView`, the single source of that condition). `AuthorizeRouteView` needs an `AuthenticationStateProvider`. ASP.NET Core registers one for Interactive Server, and the Authentication module registers its own, but a WebAssembly host has none, so a Secured page with no Authentication module made **every** page fail under WebAssembly and Auto (E2E matrix, E06).

`AnonymousAuthenticationStateProviderTemplate` (role `Blazor.Client.AnonymousAuthenticationStateProvider`) covers exactly that case (`TemplateHelper.NeedsAnonymousAuthenticationStateProvider`). It registers itself in the client `Program`, as `ThemeServiceTemplate` does. Rejected: emitting `RouteView` in the client when no Authentication module is installed. That compiles, but a Secured page would render for everyone under WebAssembly while Interactive Server denies it. Its gate excludes the Authentication module, so it never competes with that module's providers.

An existing application only gets the template's Template Output when Intent.Blazor is installed or updated. Re-running the Software Factory after an in-place module rebuild fails with a missing output target until the module is reinstalled.

## Invariant: the install seeds must be written in current element types — nothing migrates them (2026-11-26)

`resources/ui.installation.config` (here) and `resources/user-interface.installation.config` (MudBlazor) are packaged into the module's `content/` and applied by Intent Architect's `MetadataInstaller` when the module is installed. They create the starting UI package: MainLayout with Header, Sider and Body regions, a routed Home page, and a Navigation between them.

A version migration only runs when a module is **upgraded**, so it never touches a package the seed creates on a fresh install. Both seeds stayed on 1.x types after Modelers.UI 2.0 shipped: the three regions as `Layout Header/Sider/Body`, Home as a `Component` carrying the Page stereotype, and an empty `View Binding` on MainLayout. A new app therefore got orphaned regions, no routed Home, and Header and Sider templates that never matched. They now use `Region` and `Page`, with the same ids and names Modelers.UI's `Migration_02_00_00_Pre_00` produces, and the View Binding is gone: it had no mapped ends, and View Binding is UI.Core's, so it would be orphaned on an install without UI.Core.

When Modelers.UI's element types change again, rewrite both seeds in the same change. The two files are identical apart from this one's byte-order mark; keep them that way. Their authoring copy is the `Intent.Modules.Blazor.Components.MudBlazor.Metadata` application's User Interface designer. That application is still on Modelers.UI 1.x, so re-exporting a seed from it before it is upgraded would put the 1.x types back.

## Invariant: a 1.x `IsComponentModel()` check on a *parent* silently stopped meaning "is a screen" (2026-11-24)

Under Modelers.UI 1.x every screen was a Component, so `parentElement.IsComponentModel()` was the idiom for
"is this nested inside a screen?". 2.0 splits screens into **Page, Dialog and Component**, and all three carry
an "Add Contract" option — so the old check now answers `false` for anything under a Page or a Dialog.

This does not fail to compile. In `ModelDefinitionTemplateRegistration.GetModels` it meant a Contract nested in
a Page would start getting a standalone file *as well as* being emitted as a nested class in that page's
code-behind — duplicate output, from a check that still looked right. Every such check must now test all three
(`IsPageModel() || IsDialogModel() || IsComponentModel()`).

**`GetComponentModels()` is the same trap at collection level, and it is the more dangerous one.** It still
compiles and still returns results — just no longer any Pages or Dialogs. `RazorComponentStyleTemplateRegistration`
filtered only on `!HasRenderOnServer()`, so nothing failed; it simply stopped emitting a `.razor.css` for every
page and dialog, and the Software Factory then stages the developer's existing scoped CSS **for deletion**.
ProductApp's `managed-files.xml` lists `Home.razor.css`, and Home is a Page — that file was the proof. The
registration now spans `GetPageModels()`, `GetDialogModels()` and `GetComponentModels()`, bound through
`Custom Type` → `IUIElementModel` so one template still serves all three and its template id is unchanged.

**When a registration's filter does NOT mention HasPage/HasDialog, check it anyway** — those are exactly the
ones that convert silently, because there is no stereotype test left to fail.

**Expect this pattern wherever a module reasoned about "a Component" as a stand-in for "a screen."**
`Intent.Blazor.FluentValidation`'s `ValidationModelResolverHelper` has four of these deciding a validator's
namespace, with the same silent failure mode — a validator landing in the wrong folder.

Related: Modelers.UI 2.0's `ContractModel` (the renamed Model Definition) holds **properties only**. The
constructor and operation loops in `ModelDefinitionTemplatePartial` were deleted rather than re-sourced from
`InternalElement.ChildElements`: those children are exactly what the designer's own upgrade notes tell users to
delete, so generating from them would keep emitting code the model no longer considers valid.

## Multiple hosts in one application (multi-host)

An Intent application may contain more than one ASP.NET Core host project (e.g. an `Api` and a `Mobile.Api`, or a dedicated Blazor host alongside plain API hosts). Host-scoped templates — `App.Program`, `AppRazorTemplate`, `ServerImportsRazorTemplate`, `ThemeServiceTemplate`, etc. — have one instance per host project, and any factory extension or template that resolves them must loop (`FindTemplateInstances`) or scope by `OutputTarget` rather than use the singular, application-wide lookup. See `Intent.Modules.AspNetCore/CONTEXT.md` for the general pattern; this module's factory extensions (`BlazorAspNetCoreStartupInstaller`, `ThemeServiceTemplatePartial`) were fixed to follow it (2026-08-12).

## Known latent issue: `.Web` launch profile can leak into sibling ASP.NET Core hosts

`ProgramTemplatePartial.cs` (`Templates/Templates/Client/Program`), in its `IsInteractiveServer` branch, registers a `.Web` launch profile via `LaunchProfileRegistrationRequest` with `ForProjectWithRole = "Startup"`.

This correctly excludes non-ASP.NET-Core hosts (e.g. Worker SDK projects) from getting the profile, because `IForProjectWithRoleRequest.IsApplicableTo` (in `Intent.Modules.VisualStudio.Projects`) checks `template.OutputTarget.GetProject().HasRole(request.ForProjectWithRole)`, and Worker SDK projects don't carry the `Startup` role.

**It does not fully scope in a genuinely multi-Web-host application.** `Startup` is the role every ASP.NET Core executable host carries generically (see `Intent.AspNetCore.imodspec`: `Startup;App.Program`, `Startup;App.Startup`; and this module's own `AppRazorTemplate`: `<role>Startup</role>`). There is no more granular role available that identifies "this specific Blazor host and not its sibling API hosts" — so in an app with e.g. `Api` + `Mobile.Api` + a Blazor host, the `.Web` profile still gets written into `Api`'s and `Mobile.Api`'s `launchSettings.json`, not just the Blazor host's own.

Investigated alternatives (2026-08-12), all rejected:

- `this.ApplyLaunchProfile(...)` (`Intent.Modules.Common.CSharp.Templates.CSharpTemplateExtensions`) — worse: it sets no `ForProjectWithRole` at all, so it leaks into _every_ project including Worker SDK hosts.
- `this.EmitOrPublish(request)` (`IntentFileTemplateBase.EmitOrPublish<T>`, the dependency-graph-aware sibling of `Publish` used elsewhere for e.g. `ServiceConfigurationRequest.HasDependency(this)`) — no different from plain `Publish` for this request type. Confirmed via decompilation: `LaunchProfileRegistrationRequest` implements only `IForProjectWithRoleRequest` — it has no `HasDependency`/dependency-carrying member for `EmitOrPublish` to route on, so it falls back to the exact same `ForProjectWithRole`/`HasRole` filtering as `Publish`. Verified empirically against the WebAndWorker repro: identical staged diff (Api/Mobile.Api still get the leaked profile) as plain `Publish`.
- A more specific Blazor-only role — none exists; `AppRazorTemplate`'s only declared role is the generic `Startup`.

**Root cause is outside this module.** `LaunchProfileRegistrationRequest.ForProjectWithRole` (defined in `Intent.Modules.Common.CSharp.Configuration`, an external SDK package) can only filter by role name, and no role exists that's unique per ASP.NET Core host in a multi-host app. Properly fixing this would mean adding an `OutputTarget`-scoped variant of `LaunchProfileRegistrationRequest` (mirroring how `DefaultLaunchUrlPathRequest` already has `outputTarget.EmitDefaultLaunchUrlPathRequest(...)` "scoped to projects that reference your output target") to `Intent.Modules.Common.CSharp` — a change to the SDK, not to this module.

**Do not try to "fix" this again with a role string** — every role available on the Blazor host project is also present on plain API hosts in this codebase's ecosystem. The fix requires new SDK capability.

## Decision: `Prerendering` is a real setting in every render mode (2026-08-30)

The `Prerendering` setting (`d851b4d1-…`) existed from the start but was **hidden** for Interactive WebAssembly by an `Is Active Function`, and `AppRazorTemplate` ignored it for that mode anyway — WebAssembly applications always emitted a prerendering render mode. Both have been removed: the switch is offered in all three render modes and `GetRenderModeForPage()` honours it uniformly. The default is `false`, which it always was, so **existing Interactive WebAssembly applications stop prerendering on regeneration**. That is the intended uniform default and is the release note's main call-out.

The reason it matters beyond a blank first paint: **a prerendered page executes on the server**. Everything it does during `OnInitializedAsync` — including calls to authenticated APIs — is issued by the server process, not the browser. That is what surfaced the `AuthorizationMessageHandler` defect fixed in `Intent.Blazor.Authentication` at the same time; see that module's `CONTEXT.md`.

**This module has no knowledge of, and must not gain a dependency on, any authentication module.** `AppRazorTemplate` reads only `GetBlazor().ServerPrerendering()`. A Blazor application with no authentication module installed is a supported configuration, and this change behaves identically in one.

## Invariant: a `<link>` in `App.razor` must be gated on the same condition as the file it links (2026-08-31)

`AppRazorTemplate` emitted `<link href="app.css">` unconditionally, but `app.css` only ships from the `NoSamplePages` / `WasmNoSamplePages` content groups, each gated on `!ComponentLibraryInstalled` **and** a specific render mode. Any application with a component library installed — then detected as `Intent.Modelers.UI.Core` being installed, now by module id (see the decision above) — and any Interactive Auto application, which neither group covers, 404'd on `app.css` on every page load. The link had been that way long enough that the 404 read as normal.

`TemplateHelper.ShipsAppCss` is now the single source of truth for that condition, consulted by `AppRazorTemplate`; the two content-group registrations carry a comment pointing at it. **If a content group's own condition changes, change the helper in the same edit** — the two drifting apart is the whole defect.

Note `content/WasmSamplePages` and its `app.css` have **no registration at all** and are dead content. Left in place as out of scope, but do not treat their presence as evidence that combination is covered.

## Invariant: `Settings/ModuleSettingsExtensions.cs` is deliberately ignored — add new accessors by hand (2026-09-15)

`Settings/ModuleSettingsExtensions.cs` (the `GetBlazor()` / `Blazor` typed accessor for the `Blazor Settings` module settings group) is listed in `Intent.Modules.Blazor.application.output.config.xml` with `state="ignored"` (no `once-off-generated` suffix — this one is permanently protected, not a once-off seed). **This is deliberate, not an oversight.**

Un-ignoring it and re-running the Software Factory (tried while adding the `UseCustomStylesheets` setting) regenerates the file from the _currently installed_ `Intent.ModuleBuilder` templates, which use a **different naming convention** than what is on disk: `GetBlazor()` → `GetBlazorSettings()`, class `Blazor` → `BlazorSettings`, `ServerPrerendering()` → `Prerendering()`. Applying that regeneration would rename every one of those members and break every template in this module (and `Intent.Blazor.Components.MudBlazor`) that calls `.GetBlazor()` / `.ServerPrerendering()` — a sweeping, unrelated rename bundled into what should be an additive accessor addition. That drift between the on-disk names and the installed template's current convention is exactly why this file was ignored in the first place.

**When adding a new Module Settings Field Configuration to this group, do NOT unignore this file.** Hand-add the new accessor method directly, copying the exact pattern of an existing one (e.g. `EnableThemeToggle()`) with the new field's own setting id:

```csharp
public bool UseCustomStylesheets() => bool.TryParse(_groupSettings.GetSetting("<field-guid>")?.Value.ToPascalCase(), out var result) && result;
```

If the file ever needs full regeneration (e.g. deliberately adopting the new `BlazorSettings` naming), that is a separate, explicit rename migration across this module and every dependent — not something to fall into while adding an unrelated setting.

## Superseded: the `Prerendering` setting hint lived in a hand-edited `.imodspec` (2026-08-31)

The longer two-sentence hint for `Prerendering` had been hand-edited into `Intent.Blazor.imodspec`, which is generated from the model and therefore reverted on the next Software Factory run — it was lost the first time anything else regenerated the file. The text now lives on the model (`Prerendering` → `Field Configuration` → `Hint`) where it survives. **Never hand-edit `.imodspec`**; see the `module-versioning` skill for the same trap on `<version>`.

## Invariant: no hand-written C# file may ship as static content — it bypasses the weaver (2026-09-16)

`StaticContentTemplate` emits its content **verbatim**; all it does is substitute `<#= Token #>` placeholders. A `.cs` file shipped that way therefore never reaches the Roslyn Weaver, so **none of the weaver's C# style settings apply to it** — `Namespace Declaration Style`, usings placement/sorting, `.editorconfig` formatting. It is also the one `.cs` file in the output with no `[assembly: IntentTemplate(...)]` header, which is how you spot one.

`Components/Layout/UserMenu.razor.cs` was the last such file, shipped byte-for-byte identically from **two** places — this module's `content/ThemeToggle/` and MudBlazor's `content/Theme/`. It stayed block-scoped in applications that had set `prefer-file-scoped`, failing their own StyleCop rule on a file nobody wrote. It is now `UserMenuCodeBehindTemplate` (`Templates/Templates/Common/UserMenuCodeBehind/`) — a Single File C# Template built with `CSharpFile` + `.WithFileExtension("razor.cs")` + `.IntentManagedMerge()`, mirroring `RazorComponentCodeBehindTemplate`.

**When adding a `.razor` to a content folder, its code-behind goes in a template, not next to it.**

Decisions taken, and what was rejected:

- **A replacement token for the namespace declaration** — rejected. The block-scoped form needs a closing brace and an extra indent level on the body, which flat token substitution cannot express. Worse, there is no supported API in `Intent.Modules.Common.CSharp` for reading this setting at all — it belongs to `Intent.OutputManager.RoslynWeaver` (setting id `75da3fda-a64d-4161-a8a2-38614053fb1d`) — so the module would be doing a raw string lookup into another module's settings. Generating through `CSharpFile` gets this setting and every future weaver style setting for free and permanently.
- **`OverwriteBehaviour.OverwriteDisabled` (write-once)** — rejected. The two content copies disagreed: MudBlazor's `ThemeArtifacts` forced `OverwriteDisabled`, the base module's `ThemeToggle` inherited always-overwrite. `.IntentManagedMerge()` is strictly better than either — the three `[Parameter]` members stay correct on regeneration _and_ anything the developer adds survives. The cost is a one-time diff on existing applications as the weaver takes ownership; that is what makes the setting apply retroactively rather than only to newly created applications.
- **One template in this module serving both cases**, rather than one per module. `Intent.Blazor.Components.MudBlazor` depends on `Intent.Blazor`, and the two content copies were identical — keeping them in sync by hand was a standing duplication hazard.

**Cross-module floor:** `UserMenuCodeBehindTemplate` registers when MudBlazor is installed **or** Theme Toggle is enabled, exactly reproducing which applications received the file before. Because MudBlazor 2.0.5 stopped shipping its copy and relies on this template, `Intent.Blazor.Components.MudBlazor` pins `Intent.Blazor` at `2.0.5-pre.0` in its `.imodspec`. **Do not lower that floor** — MudBlazor 2.0.5 paired with Intent.Blazor 2.0.4 produces no `UserMenu.razor.cs` at all (2.0.4's `ThemeToggle` registration returns early whenever MudBlazor is installed), and the consumer's build fails on `UserMenu.razor`'s `Title` / `Trigger` / `ChildContent` bindings.

**Out of scope, deliberately:** `content/ComponentSkillSamples/**` in both modules still ships `.cs` / `.razor.cs` files as static content with the same verbatim-emission property. They are reference samples written into `.agents/skills/` for AI consumption — not compiled application code, not part of the build. Left alone.

## Invariant: removing `Secured` must remove `@attribute [Authorize]` on every component variant (2026-10-07)

`TransformTextCore()` (Client and Server `*ComponentRazorTemplateBase`) treats an existing `.razor` file as user-owned and only rebuilds the directives it manages: `@page`, `<PageTitle>` and the `Secured`-driven `@attribute [Authorize]`. It had an early return — when the model emits none of the three, return the file verbatim — and that early return skipped `RemoveManagedDirectives`. For a **Page** it never fires (`@page` is always emitted), which is why the bug did not reproduce on pages. For a plain **Component** or **Dialog**, removing `Secured` made all three empty, so the stale `@attribute [Authorize]` survived every regeneration.

The early return now strips only the `@attribute [Authorize]` directives and leaves everything else byte-for-byte. Rejected: dropping the early return and running the full rebuild path — that normalises line endings and strips `@page` / `<PageTitle>` on every non-page component, a one-time churn across every component file plus deleting any hand-added `@page` on a Component. Known residual: converting a Page to a Component still leaves its old `@page` line behind, by the same reasoning.

**One recogniser for both paths: `SecuredHelper.RemoveAuthorizeAttributeDirectives`.** The Page path (`RemoveManagedDirectives`) and the Component/Dialog early return both call it — never re-add a local `Authorize` check to either base, or the two paths drift apart again. It was introduced because the original `StartsWith("@attribute [") && Contains("Authorize")` test was simultaneously too narrow and too broad:

- _Missed_ (so a stale directive survived): `@attribute[Authorize]`, extra spaces/tabs, `[ Authorize ]`, `global::`-prefixed or `AuthorizeAttribute` names, and arguments wrapped across several lines (only the first line was dropped, leaving the rest as broken Razor).
- _Over-matched_ (deleting the developer's own code): any `@attribute` line containing the substring, e.g. `[MyAuthorize]` or `[Route("/Authorize")]`.

Deliberately left alone: combined lists such as `[Authorize, StreamRendering]` — the template never emits that form, and removing the line would also delete the other attribute. Commented-out directives (`@* ... *@`) are left too. The edge cases were verified against the compiled helper and both bases' `RemoveManagedDirectives` (via reflection) — the module has no test project.

Not covered by the template at all, by design: `[Authorize]` on the `.razor.cs` partial class (the code-behind is `Mode.Merge` and the template never emits that attribute, so it is never removed), and `@attribute [Authorize]` in a folder `_Imports.razor`. Both are hand/LLM-authored and outside what this template owns.

## Invariant: a change to any skill's text must be re-benchmarked before it ships (2026-11-24)

The agent skills this module emits (`blazor-page-*`, `blazor-dialog-*`, `blazor-app-menu`, `blazor-ux-theme-sync`, `updating-styling`) are benchmarked by the eval suite in `evals/`, which runs each case twice — once against the frozen baseline (`old_skill`, materialised from the git ref pinned in `evals/baseline/manifest.json`) and once against the working tree (`new_skill`) — then compares the two. `evals/README.md` holds the procedure; `evals/results/` holds the committed reports. The shared harness, `evals/tools/evaltool.py`, serves this module and `Intent.Blazor.Components.MudBlazor` both.

**Parity is the gate, not size.** Per case and model, over 3 runs per arm: no assertion may pass in more than one fewer run than baseline, the build must pass at least as often, and the new arm's mean judge score must be at least the baseline's lowest. Shortening a skill is only finished when that passes.

**A release that changes a sample owes its consumers a note.** The 2.1.1 reduction was planned as skill text only, on the reasoning that `SkillSampleOverwritePolicy` ties sample overwrites to the `SKILL.md` hash and so samples needed no thought. The samples then changed anyway (the ~13% sample cut, and the unrendered-`ErrorMessage` fix in the view page and edit dialog), which makes a consumer-facing consequence live: the policy keys the protection on the **skill**, never on the sample, so a consumer who edited a sample but not its `SKILL.md` loses that edit silently, while one who edited a `SKILL.md` receives nothing at all for that skill — neither the reduction nor the behaviour fixes — until they delete its `contentHash` line. State both halves in the release notes of any version that touches a sample. Reversing the policy to key on the sample's own hash would be more correct, but it changes a shared mechanism and must not ship in the same version as the content it protects.

**These cases do not run on a `Tests/` app.** Every Blazor test app has MudBlazor installed, so none of them produces the Bootstrap variants of the target files. The cases run on `evals/fixtures/bootstrap/`, a stripped Bootstrap app committed here and named by `app_dir` in each case's `run.json`. It does not track the `Tests/` apps: if these templates change the shape of what they generate, refresh the fixture by hand or the cases will measure a layout the module no longer produces.

Three things this suite taught the hard way, each of which cost a re-run:

- **A case must fail on an untouched fixture.** `boot-menu-rerun-idempotent` originally asserted only _at most once_, _still present_ and _unchanged_ — all true before any agent ran, so it scored full marks on an untouched app and measured nothing. Step 0 of the README is now that gate.
- **Editing a skill invalidates every case that loads it, not just the one that regressed.**
- **Repetition in the old text was sometimes load-bearing, and the fix is accuracy, not narration.** The old app-menu skill named only `Program.cs` for the auth registrations but repeated the check in four places, so agents kept searching until they found them in `Startup.cs`. Stated once, agents checked `Program.cs`, found nothing and concluded NoAuth — `01-auth-detected` fell to 1/3. The repair was to name both files and require the reply to say which was read.

Judge scores are the noisiest layer: re-judging the same runs against slightly reworded expectations moved scores by a full point. Treat a one-point difference as noise and look at the deterministic checks first.

**`compare` cannot read a judged arm against an unjudged one.** Running the batch without judging is a legitimate split — the runs are the slow part, judging is interactive the next day — but `compare` then reports every judge expectation as a full regression (`01-layout-matches-sample 3/3 → 0/3`), because it counts an expectation absent from the new arm's `grading.json` as zero passes. It is counting missing data as failure, and the `judge score` row is simultaneously _skipped_ (that comparison is guarded on both arms having scores), so nothing in the output says judging is what is missing. The tell is that every "regression" is a numbered grader filename rather than a check id. Either judge both arms before comparing, or compare only the expectations with `kind == "deterministic"`.

## Invariant: a CRUD skill reads `ux-tokens.css` and nothing else of the design system (2026-11-25)

The entity page and dialog skills' "Read first" list names only `ux-tokens.css`. It deliberately does **not** name `design.md`, `ux-base.css` or `ux-components.css`, and adding any of them back undoes the largest token saving these skills have.

The reasoning, in the order it has to be checked before anyone changes it:

- **Measured first.** In a generated app the old list cost ~42 KB per CRUD task (`design.md` 17.2, `ux-tokens.css` 8.9, `ux-base.css` 4.4, `ux-components.css` 11.9) against a skill text of 3.8–5.1 KB — about 60% of the whole payload, and far more than the samples. Cutting it takes a page task from ~69 KB to ~27 KB.
- **`design.md` is not a CRUD input.** It is the theme-sync skills' input — they apply it — and documents rationale a CRUD task never acts on. What a CRUD task needs is real token _names_, which live in `ux-tokens.css`.
- **The page and dialog skills differ, and the difference decides the stylesheets.** The 8 page skills carry §3's "grep each utility class name across `wwwroot/**/*.css`", so a grep already reaches `ux-base.css` and `ux-components.css` when a class is actually wanted. The 4 dialog skills carry no grep and name no utility class — their only styling rule is "inline `Style=` uses `var(--token)`" — so for them those two files supplied nothing but token names, which `ux-tokens.css` already does. That is why one identical replacement was correct for all 12 rather than two variants.
- **The theme-sync skills were not touched.** `blazor-ux-theme-sync` still reads `design.md` in full, correctly.

If a styling regression ever points here, the repair is to state the grep more firmly in §3 — not to restore a read. Restoring `design.md` to a CRUD skill puts 17 KB back on every page, dialog, view and search task to supply something the task does not use.

**The frontmatter `paths:` globs are a separate mechanism and cost nothing.** They remain `**/design.md`, `**/ux-base.css`, `**/ux-components.css`. `paths` (and its aliases `applyTo` / `appliesTo` / `globs`) is an _inclusion gate_ — the skill is offered when a chat attachment matches one of them — not a preload list. Narrowing them would change which skills are offered, not how many tokens one costs.

## A worktree cannot pick up a rebuilt module until its asset repository points inside the worktree (2026-11-25)

`Tests/intent.repositories.config` had one entry, `..\..\.intent-modules`. Relative to `Tests/` that resolves to `D:\Dev\.intent-modules` in the main checkout and is correct there — but in a git worktree it resolves to a path that does not exist, and **nothing reports it**. The symptom is a Software Factory run returning _0 changes_ after a module change that is genuinely present: the module build succeeds, the `.imod` is written, `install_or_update_modules` even answers "Reinstalled", and the DLLs under `Tests/.intent/modules/**/lib/` keep their old timestamp because there was no newer source to read.

Fixed by adding a second entry, `Worktree` → `..\Modules\Intent.Modules`, which is where this repository's packager drops and is therefore correct in a worktree and in the main checkout alike. `Modules/intent.repositories.config` already used exactly this pattern for the module solution; the Tests solution simply never got it.

Two things worth keeping in mind when this shape recurs:

- **The timestamp on the installed DLL is the quickest discriminator.** Compare it against the `.imod` the build just wrote. A stale DLL means the install found nothing newer, which is a repository-address problem, not a template problem — and no amount of re-installing or renumbering fixes it.
- **A module version bump makes the failure loud.** Re-installing the _same_ version silently reuses the cache, so it looks like success. Asking for a version the cache does not hold turns a silent no-op into a visible update, which is how this was finally confirmed.

## Decision: the README owns the Blazor upgrade path; the designer's notes stay generic (2026-11-30)

Intent.Modelers.UI's "Upgrading from 1.x" tells framework modules' users to "follow their own upgrade notes", so the README's "Upgrading to 3.0" section is the single place for the Blazor-specific consequences: the UI.Core precondition, which modules move together, region files chosen by name (`LayoutRegions`), and the code-behind changes. It points at MudBlazor's "Upgrading to 3.0" for the restore steps rather than repeating them, so those stay in one place.

Intent.Modelers.UI is named in plain text, without a link. Its `.imodspec` has no `<projectUrl>`, and the page its release notes link to (`modules-common/intent-modelers-ui`) returned 404 under both `modules-common` and `modules-dotnet` on 2026-11-30. Add the link once the page is published.

## Decision: security is read through `GetSecurity()`, and Unspecified is never Unsecured (2026-12-01)

Intent.Modelers.UI 2.0.0-pre.1 lets `Secured` sit on a folder or the package, adds `Unsecured`, and exposes the effective result as `IElement.GetSecurity()` (`UISecurity`: Secured with requirements, Unsecured, or Unspecified). This module no longer reads Secured off an element: `UIElementStereotypes.HasSecured/GetSecureds` and the Secured id constants are gone, and everything goes through `SecuredHelper.AuthorizationAttributes(UISecurity, template)`.

- **One `[Authorize]` per requirement**, never merged. ASP.NET Core ANDs several `[Authorize]` attributes, which is the rule; merging roles of different requirements would turn AND into OR. Roles within a requirement are one comma-joined list (any-of). The policy is written before the roles, as it always was.
- **Unsecured emits `[AllowAnonymous]`; Unspecified emits nothing.** This module sets no fallback authorization policy, so today the two behave the same at runtime, but the model distinction is kept: the day a fallback exists, Unspecified pages are covered by it and Unsecured pages must stay reachable.
- **Preserved files:** `RemoveAuthorizeAttributeDirectives` strips `@attribute [AllowAnonymous]` as well as `[Authorize]`, with the same whole-line care, so flipping a page between Unsecured and Secured never leaves both. It is the one recogniser for both bases, as before.
- **`TemplateHelper.RoutesUseAuthorizeRouteView` asks `GetSecurity().IsSecured` of every Layout, Page, Dialog and Component**, not `HasStereotype("Secured")`; a Secured folder or package otherwise left the routes on `RouteView` and the pages unprotected. It evaluates every screen once per call, so a Secured-and-Unsecured conflict surfaces here as an `ElementException` naming the element.
- **Name clash to remember:** Intent.Blazor.Authentication has its own `GetSecurity(this UserInterfacePackageModel)` for its Security Type stereotype, unrelated to Modelers.UI's `GetSecurity(IElement/IPackage)`. Authentication, MudBlazor and FluentValidation had to move to Modelers.UI pre.1 with this module (restore failed with NU1605 otherwise, since each references Intent.Blazor). Authentication still compiles: its calls take a `UserInterfacePackageModel`, so its own extension is the closer match. A call site that holds a plain `IPackage` would bind to Modelers.UI's instead, so check the receiver type if one is added.
- **Not done, deliberately:** `Api/ComponentModelStereotypeExtensions.cs` still carries a stale Secured accessor set. It is generated from the Module Builder model (a Secured stereotype extension on Component, left from 1.x) and nothing calls it any more; removing it is a Module Builder model change, not a code edit. The Authentication module's Login/Register pages are not marked Unsecured by this change, since nothing here secures pages by default.
- **Verified in BlazorServerTests (2026-12-01):** package Secured, `Account` folder and Home Unsecured, `CustomerSearch` Secured(Roles = "Admin, Customer"), `CustomerAdd` with two Secured. Output is one `[Authorize]` per requirement (innermost first, package last), `[AllowAnonymous]` on the Unsecured folder's pages and Home, and the individually Secured `Manage` pages unchanged. Secured plus Unsecured on one page fails the run with an `ElementException` naming the page, and a hand-written `@attribute [AllowAnonymous]` on a Secured page is removed. Every other Blazor test app regenerates with no changes on Modelers.UI 2.0.0-pre.1. Not exercised: `[AllowAnonymous]` through a Secured package for a WebAssembly app, and a Policy-based Secured.
- **Version (2026-12-01):** the 3.0 line was already published at 3.0.0-pre.0 (public feed), so this work moved Intent.Blazor, Authentication and MudBlazor to 3.0.0-pre.1 and FluentValidation to 2.0.0-pre.1. The last three changed only their Modelers.UI dependency; they had to move because each references Intent.Blazor. Intent.Blazor.HttpClients was not touched and stays at 5.0.0-pre.0. The Tests apps were updated to the new versions.

## Invariant: a Call Service response is a different mapping element on each screen type (2026-12-01)

Modelers.UI 2.0 defines the Call Service Response Mapping once per screen type, so the "response" static element a mapped end reads from has a different id on a Component (`2f68b1a4-…`), a Page (`616f2c2d-…`) and a Dialog (`bb0d8f94-…`). `RazorFileExtensions.GetCallServiceOperation` tested for the Component's alone, which is all a 1.x model had. A Page or Dialog fell into the generic branch, whose replacement was keyed on the Component id, so `Model = GetCustomersQuery.response` was emitted and the code-behind did not compile. It stayed hidden because the Tests apps' mapping paths still named the old Component element, so their output matched; the Modelers.UI pre.1 upgrade re-pointed them at the Page and showed it in BlazorServerTests' `CustomerSearch`. The three ids are now one set, used for both the direct-assignment case and the replacement. If Modelers.UI adds a screen type with a Call Service Response Mapping, add its response element here.
