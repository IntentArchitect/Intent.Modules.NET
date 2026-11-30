# Intent.Blazor.Authentication — Context

The durable _why_ behind this module's design. Read before modifying it.

## What the module is responsible for

Generating the authentication wiring for a Blazor application across three **Authentication** modes (ASP.NET Core Identity, JWT bearer, OIDC password flow) and three **Render Modes** (InteractiveServer, InteractiveWebAssembly, InteractiveAuto). Both axes vary independently, which is the single biggest source of complexity here.

## Invariant: some templates are shared across authentication modes

This is the trap to know about before changing anything.

`CanRunTemplate` for these three templates gates on **render mode only** — they run for every authentication mode:

| Template                                              | Gate                                    |
| ----------------------------------------------------- | --------------------------------------- |
| `AccessTokenResponseTemplate`                         | `!IsInteractiveServer()` OR JWT OR OIDC |
| `PersistentAuthenticationStateProviderTemplate`       | `!IsInteractiveServer()`                |
| `UserInfoTemplate`                                    | none — always runs                      |
| `PersistingServerAuthenticationStateProviderTemplate` | `IsInteractiveWebAssembly()`            |
| `ServerAuthorizationMessageHandlerTemplate`           | none — always runs (see below)          |

So a change that looks mode-specific is not. **Branch on `this.GetAuthenticationType()` inside the template rather than editing it for one mode**, or you will silently break another. The auth-service templates (`OidcAuthServiceConcrete`, `JwtAuthServiceConcrete`, `AspNetCoreIdentityAuthServiceConcrete`) _are_ one-per-mode and can be edited freely.

The concrete instance of this trap, from the 2.0.2 OIDC fixes: adding `[JsonPropertyName("access_token")]` to `AccessTokenResponse` is **required** for OIDC (RFC 6749 §5.1 token responses are snake_case) and **breaks JWT** (its ASP.NET Core Identity backend returns camelCase, which `JsonSerializerDefaults.Web` already matches case-insensitively). Both correct answers, one shared template.

## Decision: OIDC ships no browser-side token refresh

JWT keeps its browser-side refresh — `refresh` is a real ASP.NET Core Identity endpoint and the refresh token is already in the browser, so refreshing there costs nothing extra.

OIDC deliberately has none. An OIDC provider expects a form-encoded `grant_type=refresh_token` at `connect/token`; doing that from the browser needs a `client_id` there, which means a **public client registration plus browser-origin CORS**. That forfeits precisely the security property that makes the server-side OIDC design better than a browser-side one. "Access token expired → back to the login page" is the accepted behaviour instead.

**If refresh is ever wanted for OIDC, build it as a server-side endpoint**: read `refresh_token` from the auth cookie, call the IdP with `client_id` + `client_secret`, re-issue the cookie, return the new access token. That is the only variant needing neither a secret nor a public client in the browser.

## Decision: `UserInfo` carries no refresh token, and no `ClientId`

`UserInfo` is handed to the WebAssembly client via `PersistAsJson`, which embeds it **unencrypted in the prerendered HTML** and then keeps it in WASM memory — readable by any XSS, and a refresh token outlives an access token by a long way. It therefore carries `RefreshToken`/`RefreshUrl` only in JWT mode, where the browser-side refresh actually consumes them.

`RefreshUrl` is also a smell worth not repeating: it is application configuration (`TokenEndpoint:Uri`), identical for every user and request, riding on a per-user session DTO.

**Do not add a `ClientId` property.** This was considered and rejected — it is app config, not user info. An OAuth `client_id` is public per RFC 6749 §2.2, so if something client-side needs it the channel is the generated `<Client>/wwwroot/appsettings.json`, which the client `Program.cs` already loads via `LoadAppSettings` (the same route as `Urls:*`).

## Invariant: account routes come from the model, not from constants

The **"Security Type"** stereotype's page-tagging script creates the Login/Register/etc. `Page` elements, stamps each with a `blazor-auth-page-id` metadata key, and sets the `Page` stereotype's `Route` (`/Account/Login` for the login page in all three modes). The user can then edit that route in the User Interface designer.

Redirects are therefore resolved through `SecurityHelperExtensions.GetLoginRoute()`, which finds the element tagged `identity-login` / `jwt-login` / `oidc-login` and reads its `Page.Route`, falling back to `/Account/Login`. **Do not hardcode account routes in templates** — that is what drifted into `auth/login` and `/account/login` before 2.0.2.

Note `blazor-auth-page-id` is matched against an explicit set of three ids, not an `EndsWith("-login")` test, because `external-login` is a different page that would also match.

`/auth/logout` is _not_ emitted by this module — the page-tagging script has no logout route. The module's own logout target is `Account/Logout`, the endpoint mapped by `IdentityComponentsEndpointRouteBuilderExtensions`.

## Decision: account pages are Pages, looked up through the shared Razor base (2026-11-26)

3.0.0 moved to Intent.Modelers.UI 2.0 and Intent.Blazor 3.0. Modelers.UI 2.0 split 1.x's single `Component` type into `Page`, `Dialog` and `Component`, and the `Page` stereotype now applies only to a `Page`; Intent.Blazor 3.0 gives a route only to a `Page`. Three things followed, and the second is the one to remember:

- **The page-tagging script creates `Page`s** (shared pieces stay `Component`s), finds what it manages across both types, and converts a 1.x-era page in place with `convertTo("Page")`, which keeps the id, children, stereotypes and associations (the script re-stamps its `blazor-auth-page-id` metadata straight after). Rejected: deleting and recreating, which would change the id and so the generated file path, orphaning the developer's edited page.
- **The template lookups had been failing silently, not loudly.** `AuthPageDefaultContentFactoryExtension` asked for `RazorComponentTemplateBase<ComponentModel>`, but Intent.Blazor 3.0's Page, Dialog and Component Razor templates all derive from `RazorComponentTemplateBase<IUIElementModel>`. Only `SecurityHelperExtensions` broke the build; the factory extension compiled and simply found nothing, so no account page would have been seeded. **Ask for the shared `IUIElementModel` base, never a concrete screen model.** The code-behind templates share no model-typed base (`CSharpTemplateBase<PageModel>` / `<DialogModel>` / `<ComponentModel>`), so they are found as `ICSharpFileBuilderTemplate` and matched to the Razor template by element id through `ITemplateWithModel`. `IUIElementModel` lives in `Intent.Modules.Modelers.UI.Api`, hence `GlobalUsings.cs`.
- **The Profile region is a `Region` named "Profile"**, matched case-insensitively as `Intent.Blazor`'s `LayoutRegions.Profile` does.

**Existing applications need no migration from this module.** Modelers.UI 2.0's own upgrade migration retypes every Component carrying the Page stereotype to Page, keeping its id, which covers every account page 2.x modelled. A 3.0.0-pre.0 Version Migration doing the same for tagged pages was written and then removed: Authentication 3.0 requires Modelers.UI 2.0, so by the time it could run there was never anything left to convert. Verified on `Blazor.InteractiveServer.AspNetCoreIdentity` (2.1.0 → 3.0.0-pre.0): all 29 pages became Pages with ids, Routes and Navigations intact, the 3 shared pieces stayed Components, the Software Factory produced no changes, and deleting `LoginIdentity.razor`/`.razor.cs` re-seeded them with `@page "/Account/Login"` and the same code-behind members. The script's `convertTo("Page")` branch is therefore a fallback for a page that is still a Component for some other reason, not the upgrade path. (Modelers.UI's README said the opposite until 2026-11-26, which is why the migration was written.)

**Known, not fixed here:** `LoginPageContent.BuildCodeBehind` adds a `NavigationManager` property only when `code.Template is RazorComponentTemplateBase<...>`, but `code.Template` is always the code-behind template there, so that branch has never run in any version. Left as it was rather than change OIDC login output inside a migration fix.

## Decision: switching the Authentication type never asks (2026-11-28)

Changing the Security stereotype's Authentication property runs its on-changed script, which adds and removes the modelled Account pages. **It applies the switch without a confirmation dialog, whoever makes the change.** It logs every outcome instead: switched (with the added and removed counts), or the sync failing (the old value is restored). An agent sees only the log and the change list.

Why the dialog went, at the developer's decision:

- **The script cannot tell a person from an agent.** The scripting API gives an on-changed script no caller context, and `dialogService.confirm` behaves the same for a click in the property panel and a `run_designer_script` call. "Ask only when a person switches" is not possible from a module; it would need Intent Architect to expose the caller. Ask the Intent support team rather than guessing from timing or state.
- **The dialog broke agents both ways.** Through an external MCP client (`Intent.McpServer.exe`, `.mcp.json`) `confirm` throws because no one can answer, and until 3.0.0 that took the Cancel path and silently undid the switch. The 2026-11-27 fix applied the switch when the error said "external MCP client". Under Intent's own chat (ACP), though, the dialog is real: it waited for a click, `run_designer_script` sometimes returned at once while it stayed open (property already new, `element.getMetadata("authentication")` and the Account pages still old), and an unattended run left it open indefinitely. The new-app test run hit this on 11 apps at once (verified in `AuthDialogTest` and `BlazorNewDemo`).
- **What a person loses** is the warning before Account pages are removed. One Ctrl+Z reverts the whole switch, because the on-changed script's page changes land in the same undo step as the property change: verified on `N03.Server.Mud.Jwt` in `BlazorNewDemo` (JWT → OIDC in the property panel removed 6 pages; one Ctrl+Z restored the property, the stored `authentication` metadata and all 17 elements). Any generated file is still subject to the Software Factory's change review.

Do not reintroduce a confirmation in this script without a typed way to tell the caller apart.

## Decision: the server never uses WebAssembly authentication APIs (2026-08-30)

The single most confusing thing about this module used to be that **WebAssembly auth APIs were being registered on the server**. Three consequences, all now removed:

1. `HttpClientConfiguration` (from `Intent.Blazor.HttpClients`) is generated into the shared `.Client` project, and in two-project render modes **both hosts call `AddHttpClients`** — the server reaches it via `AddClientServices`. So the `AuthorizationMessageHandler` it attaches by default landed in the server container. That handler caches the token and the built `Authorization` header in unsynchronised instance fields and refreshes only near expiry, so on the server **one cached token was shared across every request and every user** for the handler chain's lifetime (2 min default).
2. `ServerAddAuthentication` registered `services.AddApiAuthorization()` for every non-Interactive-Server mode. That is a WebAssembly API; it registers `IAccessTokenProvider` as a **cast** of the resolved `AuthenticationStateProvider`. In Interactive Auto that provider is `PersistingRevalidatingAuthenticationStateProvider`, which does not implement it — `InvalidCastException` on startup.
3. `PersistingServerAuthenticationStateProvider` implemented `IAccessTokenProvider` only to satisfy that cast. Its `RequestAccessToken()` called `GetAuthenticationStateAsync()`, which throws _"Do not call GetAuthenticationStateAsync outside of the DI scope for a Razor component"_ when the provider was built in `IHttpClientFactory`'s own scope — the exception the whole fix started from — and it reported every token as `Expires = DateTimeOffset.MaxValue`.

**The rule now: `AddApiAuthorization()`, `AuthorizationMessageHandler` and `IAccessTokenProvider` are browser-only.** The server forwards its token through `ServerAuthorizationMessageHandler`, which reads the `access_token` claim off `IHttpContextAccessor.HttpContext` **per call, caching nothing**, and only attaches it when the request URI matches one of the authorized URLs it was constructed with. The no-caching property is the entire point of the type — do not "optimise" it.

## Decision: the handler is attached per host, not baked into the shared class (2026-08-30)

The obvious fix — have `AddHttpClients` attach the right handler — is impossible: it is _one_ generated method in _one_ shared project, called by both hosts. So `Intent.Blazor.HttpClients` keeps `AuthorizationMessageHandler` as its default (it has no dependency on this module and must keep working without one) and additionally emits `AddApiAuthorizationHandler(configuration, handlerFactory)`. This module removes the default and calls that method once per host:

- `ServerAddAuthentication` → `new ServerAuthorizationMessageHandler(IHttpContextAccessor, urls)`
- `ClientAddAuthentication` → `AuthorizationMessageHandler.ConfigureHandler(authorizedUrls: urls)`, which is byte-for-byte what `AddHttpClients` used to build, so browser behaviour is unchanged.

Both sides are found **structurally, by metadata** — `authorization-handler` on the statements to strip, `api-authorization-handler` on the `CSharpFile` to test before wiring. The previous implementation matched the emitted text `"AddHttpMessageHandler"`, which broke as soon as anything else added a handler to the same chain. See `Intent.Modules.Blazor.HttpClients/CONTEXT.md` for the contract and why the file-level key must be read rather than the generated method (`AddClass`'s callback does not run until build time, so `Classes[].Methods` is empty during registration — an ordering trap that cost a full debugging cycle).

There is deliberately **no `<dependency>` on `Intent.Blazor.HttpClients`** — an application can have authentication and no service proxies. Both hooks null-guard the template instance and skip silently when the metadata is absent, which is also what happens against an older `Intent.Blazor.HttpClients`.

`ServerAuthorizationMessageHandlerTemplate` was roled `Blazor.Client` in `Components/Account/Shared`, which would have put a class needing `IHttpContextAccessor` into the WebAssembly project. It is now `Startup,Blazor` in `Common`, and lives under `Templates/Server/`. **Its template id changed** to `Intent.Blazor.Authentication.Templates.Server.ServerAuthorizationMessageHandlerTemplate`.

**It adds no NuGet package (2026-11-28).** Because it is roled into the ASP.NET Core host, `IHttpContextAccessor` and `HttpContext` come from the Web SDK's framework reference. It used to add `Microsoft.AspNetCore.Http.Abstractions` 2.3.x anyway, which NuGet reports as `NU1510` (redundant, "will not be pruned") — two warnings on every auth app's host (upgrade-path finding F36; Intent.Blazor's layout dropped the same reference for the same reason). Do not re-add it: if this template is ever roled into a non-Web-SDK project, gate the reference on that project instead. The `MicrosoftAspNetCoreHttpAbstractions` registration in `NugetPackages.cs` is now unused and left in place. The Software Factory does not remove a package reference no template asks for, so applications generated earlier keep theirs until the developer removes it (the release note says so).

## Invariant: the circuit-aware `CurrentUserService` and `ISetUserContext` are Interactive Server only, together (2026-11-27)

`CurrentUserServiceImplementation` rewrites `CurrentUserService` to read the user from the `AuthenticationStateProvider` and to implement `ISetUserContext`, which Intent.Blazor's `ScopedExecutor` uses to hand the circuit's user to a new DI scope. That only matters where screens dispatch commands and queries in-process, which is Interactive Server; with WebAssembly and Auto the screens call the API over HTTP, and the API's default HttpContext-based `CurrentUserService` is right. The rewrite used to be skipped only for WebAssembly while `SetUserContextInterfaceTemplate` ran only for Interactive Server, so every Auto app with authentication failed to compile (found by the E2E matrix, E05). Both now gate on `IsInteractiveServer()`; keep them on the same condition.

## Config keys this module owns

Emitted as placeholders via `ApplyAppSetting` in each auth service template's `BeforeTemplateExecution`, consumed by `ServerAddAuthentication`:

- `TokenEndpoint:Uri` — base address of the `"jwtClient"` / `"oidcClient"` `HttpClient`. **The OIDC value needs a trailing slash** because `OidcAuthService` posts to the _relative_ `connect/token`; without it a sub-path such as `/identity/` is discarded. JWT posts to `/login` with a leading slash, so its value has no trailing slash — the difference is deliberate, not an oversight.
- `Authentication:OIDC:{ClientId,ClientSecret,DefaultScopes}` — bound to `OidcAuthenticationOptions`.

## Generated-code gotchas found the hard way

- **The `CSharpFile` builder splits zero-argument invocations.** `AddStatement("x = Foo();")` and `AddAssignmentStatement("x", new CSharpStatement("Foo();"))` both emit `Foo(\n);`. Statements with arguments are fine. Emit such calls inside a raw `AddStatements(@"…").ConvertToStatements()` block.
- **Do not mark a generated method `Async()` unless the emitted body awaits something.** Gating a branch out of a method can leave it awaitless, which emits a CS1998 warning into every generated application. `PersistentAuthenticationStateProvider.RequestAccessToken` is `async` for JWT and wraps its returns in `ValueTask.FromResult` for the other modes for exactly this reason.
- `Templates/TemplateExtensions.cs` is `Mode.Fully` generated — put hand-written helpers in `Api/SecurityHelperExtensions.cs` instead.
- Bumping this module's version in a JWT consumer adds a `Components/Account/Shared/_Imports.razor` entry to its `.managed-files.xml` without emitting the file. Pre-existing, reproduces with unmodified templates, unrelated to template changes — noted so it is not re-diagnosed as a regression.

## Verifying a change to this module

`dotnet build` proves nothing about generated output. The consumer test applications under `Tests/` are the real check — eleven of them install this module:

`Blazor.Interactive{Server,Auto,WebAssembly}.{AspNetCoreIdentity,Jwt,Oidc}`, `BlazorNoMudBlazor`, `BlazorServerTests`.

Because the two axes are independent, **an OIDC-motivated change must be regenerated and rebuilt against the JWT and Identity apps too**, not just the OIDC ones.

## Invariant: OIDC has a LOCAL login page — `!IsOidc()` is never the account-UI gate (2026-08-31)

This module's OIDC mode is the **resource-owner password credentials flow**, not an IdP redirect. `OidcAuthService` posts `grant_type=password` to `connect/token`, and the "Security Type" page-tagging script creates an `oidc-login` page which `AuthPageDefaultContentFactoryExtension` maps to `LoginPageContent` — the same hand-rolled `login-input-*` form Identity and JWT get.

So an OIDC application has account UI and needs everything that styles it. The comment _"OIDC redirects to an external IdP — no local account UI"_ had been copied into four gates (`AccountThemeStaticContentTemplateRegistration`, `MudBlazorAccountThemeStaticContentTemplateRegistration`, and both account-CSS wireups) and was wrong in all four: OIDC applications got the markup and no stylesheet. **The correct gate for anything account-UI is `!IsNone()`** — every other mode has a local login. If OIDC ever gains a true redirect-to-IdP variant, that is a new mode, not a reinterpretation of this one.

The same mistake survived in two more gates until 2026-11-27: the `Account/Pages` static-content registrations (MudBlazor and plain) shipped `_Imports.razor` for `IsBearerTokenJWT()` only. OIDC therefore had no `[ExcludeFromInteractiveRouting]`. Its login page was routed interactively: "Not found" under Auto and WebAssembly (the client router has no server pages), and no `HttpContext` to sign in under Server. Found by the E2E matrix (E05). Every `Tests/Blazor.Interactive*.Oidc` app had the gap, because those apps are only generated, never run. Both gates are now JWT or OIDC. Identity keeps its own branch, because it ships more.

The `Account/Shared` registrations' JWT-only gates were left alone: in 3.0 their content is only an `_Imports.razor` whose sole line is empty outside Identity. The shared account components (`StatusMessage`, `AccountHero`, `UxField`, `UxIcon`) are modelled Components that the Authentication switch creates, so whether OIDC gets them is decided there, not by a static-content gate. E05 showed it doesn't get `StatusMessage` (RZ10012, inert HTML).

## Decision: the account stylesheet link anchors on `{Project}.styles.css` (2026-08-31)

`WireupAccountCssExtension` inserts `<link href="ux-account.css">` **above** the `{Project}.styles.css` link. Rejected alternatives and why:

- **`app.css` (the previous anchor)** — `Intent.Blazor` now emits that link conditionally (`TemplateHelper.ShipsAppCss`), so it is absent from most applications and the wireup would silently no-op. It was already the wrong anchor for a second reason: nothing guarantees it exists.
- **Below `ux-mudblazor.css`** — that element is itself inserted by another module's `AfterBuild` callback at the same priority (100), so whether it exists when this callback runs depends on registration order. Anchoring to it is a race.
- **Below `ux-components.css`** (what `Intent.Blazor.Components.MudBlazor` uses) — same race, with the worse failure: if MudBlazor's callback runs _after_ this one, `ux-mudblazor.css` lands _below_ `ux-account.css` and the cascade inverts.

`{Project}.styles.css` is emitted unconditionally by `AppRazorTemplate`, sits last in the head, and no module repositions it. Inserting above it gives both orderings the sheet needs: **after** `ux-mudblazor.css` (sections 2–4 of `ux-account.css` beat `.ux-gradient-primary` by cascade order, not `!important` — link it earlier and the full-bleed frosted-banner bug returns) and **before** the scoped bundle, so a page's own `.razor.css` still wins.

The two variants (`content/Theme` and `content/ThemeMudBlazor`) share one href, so the wireup is deliberately MudBlazor-agnostic and there is one extension, not two. `WireupMudBlazorAccountCss` was deleted; it differed only by an inverted MudBlazor check and emitted the identical link.

## Known latent issue: the scoped `.razor.css` seed for account pages never fires (2026-08-31)

`AuthPageDefaultContentFactoryExtension` looks up a `RazorComponentStyleTemplate` per auth page and seeds it from `*PageContent.BuildStyleContent`. **That branch is unreachable in every configuration.**

`RazorComponentStyleTemplateRegistration.GetModels` (in `Intent.Blazor`) filters `.Where(model => !model.HasRenderOnServer())`, and the "Security Type" stereotype's page-tagging script stamps `Render On Server` on **every** Account page and shared component unconditionally, in all three Authentication modes — deliberately, because several of them reference Server-only generated helpers (e.g. `IdentityRedirectManagerTemplate`) and a Client→Server reference would close a cycle. So no style template instance exists for any account page, `styleTemplate` is always null, and the loop `continue`s before it can seed anything.

Confirmed empirically: no `Components/Account/**/*.razor.css` appears in any test application's `.application.managed-files.xml`. **The `.razor.css` files sitting in the test applications are untouched leftovers from the removed per-page template pairs** — still tracked in git, no longer regenerated by anything. Deleting one does not bring it back.

Consequences to know before "fixing" this:

- `BuildStyleContent` on ~20 `*PageContent` classes is dead code today. It is kept because it is the intended shape, and because the section below explains why the global sheet must carry the same rules regardless.
- The global `ux-account.css` is therefore the **only** source of account-page styling in practice, which makes the overlap described below load-bearing rather than merely defensive.
- A `File.Exists` guard was added around the seed in 2.0.2-pre.7 so that it is once-off _if_ it ever becomes reachable — matching the two Home-page extensions. It changes nothing observable today.

Making it reachable is a real design change, not a one-line fix: it means either registering style templates for server-rendered components (deciding which project the `.razor.css` lands in) or accepting the global sheet as the single source and deleting the dead builders.

## Decision: section 7 of `ux-account.css` deliberately overlaps the scoped page CSS (2026-08-31)

`LoginPageContent.BuildStyleContent` (and ~20 sibling `*PageContent` classes) emit the identity input/checkbox styling into each page's scoped `.razor.css` using `::deep`, per the direction in `Intent.Modules.Blazor/docs/css-architecture.md`. Section 7 of `ux-account.css` says the same thing globally. **Keep both.** Default content is first-generation-only, so any application generated before the scoped CSS existed has the markup and no page-level styling — the global sheet is its only source. Sections 1–5 are not duplicated anywhere and cannot be: they target MudBlazor's own component-rendered markup (`.mud-paper.ux-gradient-primary`, `.mud-main-content`), which no page-scoped sheet can reach.

## Invariant: `AccessTokenResult(RequiresRedirect, ...)` needs a non-null `InteractiveRequestOptions` (2026-09-11)

`AccessTokenNotAvailableException.Redirect()` (decompiled from the shipped `Microsoft.AspNetCore.Components.WebAssembly.Authentication` assembly, 8.0.11 through 10.0.9 — the constructor and `Redirect()` behaviour is unchanged across those targets) is: `if (_tokenResult.InteractionOptions != null && _tokenResult.InteractiveRequestUrl != null) _navigation.NavigateToLogin(...); else _navigation.NavigateTo(_tokenResult.RedirectUrl);`.

The working branch needs **both** `InteractiveRequestUrl` _and_ `InteractionOptions` non-null. The 4-arg `AccessTokenResult` constructor `(status, token, interactiveRequestUrl, interactiveRequest)` sets `InteractiveRequestUrl` correctly from its 3rd argument, but if the 4th argument (`interactiveRequest`) is passed as `null`, `Redirect()` falls into the `else` branch and reads `RedirectUrl` instead — a property only the separate, obsolete 3-arg constructor `(status, token, redirectUrl)` ever sets. Since the 4-arg constructor never touches it, `RedirectUrl` stays at its default (`null`), and `Redirect()` navigates to `null` / no-ops instead of the login page.

**The fix is not to reach for the obsolete 3-arg constructor** — it is to actually populate the 4th argument: `new AccessTokenResult(AccessTokenResultStatus.RequiresRedirect, null, loginUrl, new InteractiveRequestOptions { Interaction = InteractionType.GetToken, ReturnUrl = returnUrl })`. This is the officially-supported, non-obsolete path — it's exactly what the SDK's own `NavigationManagerExtensions.NavigateToLogin(manager, loginPath)` convenience overload does internally when building its own request. `PersistentAuthenticationStateProviderTemplatePartial.cs` does this instead of suppressing CS0618 around the obsolete overload.

## Non-finding: `IAccessTokenProvider` DI override is not needed (2026-09-11)

An external bug report claimed `ClientAddAuthentication` must explicitly re-register `AuthenticationStateProvider` and `IAccessTokenProvider` **after** `AddApiAuthorization()`, arguing registration order determines which provider `IAccessTokenProvider` resolves to. Investigated and not reproducible against the actual framework behaviour:

`AddApiAuthorization()` registers both `AuthenticationStateProvider` and `IAccessTokenProvider` via `TryAddScoped` (confirmed by decompiling the shipped SDK, net6 through net10). Its `IAccessTokenProvider` registration is a **lazy factory** — `sp =>
(IAccessTokenProvider)sp.GetRequiredService<AuthenticationStateProvider>()` — resolved at call time, not at registration time. `ClientAddAuthentication` registers the custom `PersistentAuthenticationStateProvider` as `AuthenticationStateProvider` via a plain `AddSingleton` (not `TryAdd`), which always wins as the final descriptor **regardless of call order** relative to `AddApiAuthorization()`. So `IAccessTokenProvider` already resolves to the custom provider today, with no explicit override needed.

**Do not add an explicit `IAccessTokenProvider` override on the strength of an external report alone — re-verify against the then-current SDK first.** This non-finding depends on `AddApiAuthorization()`'s use of `TryAddScoped`/a lazy factory, which is SDK behaviour this module does not control and which could change in a future release.

## Invariant: the host run call is found by `host-run` metadata, not by text (2026-10-16)

`ServerAddAuthentication` inserts `app.MapAdditionalIdentityEndpoints();` above the host run call. It used to find that call by the text `app.Run();`. Since `Intent.AspNetCore` 6.1.7, `ProgramTemplate` re-emits whatever run call the developer has written, for example `await app.RunAsync();`. A text match would silently stop inserting the endpoints for those developers, so the lookup now uses `s.HasMetadata("host-run")`, which `ProgramTemplate` sets on every run call it emits. Don't go back to matching the text. See *The run call is detected from the existing `Program.cs`* in `Intent.Modules.AspNetCore/CONTEXT.md`.
