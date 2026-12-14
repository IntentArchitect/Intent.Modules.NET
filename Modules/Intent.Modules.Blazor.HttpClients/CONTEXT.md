# Context: Intent.Blazor.HttpClients

## Purpose

Generates typed `HttpClient` proxies for Blazor applications against referenced RESTful service contracts, plus the `HttpClientConfiguration` static class that registers them (`AddHttpClients`) and resolves each proxy's base address from `Urls:{ApplicationName}` configuration.

## Invariant: this module depends on no authentication module

`Intent.Blazor.HttpClients` depends on neither `Intent.Blazor` nor `Intent.Blazor.Authentication`, and **must not acquire either dependency**. A Blazor application with service proxies and hand-rolled or no authentication is a supported configuration, as is a non-Blazor consumer (`CleanArchitecture.Comprehensive`, `MinimalHostingModel` install this alongside `Intent.Blazor.WebAssembly`, with no auth module at all).

Everything below follows from that constraint.

## Decision: the authorization handler is host-supplied, but the WebAssembly one stays the default (2026-08-30)

`HttpClientConfiguration` is generated **once**, into the `.Client` project, and in a two-project Blazor application **both hosts call `AddHttpClients`** — the server reaches it through `AddClientServices`. So whatever handler `AddHttpClients` attaches lands in the _server's_ DI container too. The handler it attaches, `AuthorizationMessageHandler`, is a WebAssembly component: it caches the token and the built `Authorization` header in unsynchronised instance fields, which is fine for a single-user browser and actively unsafe on a server, where one handler instance is shared across every request and every user for the handler chain's lifetime.

The fix is **not** to change what `AddHttpClients` attaches. It is to let each host supply its own:

- `AddHttpClients` **keeps** attaching `AuthorizationMessageHandler` by default. It is the fallback for every consumer that has no host supplying a handler, and with no auth module installed the generated output is byte-identical to before this change. Do not make this conditional on an auth module — this module cannot see one.
- A second method, **`AddApiAuthorizationHandler(IServiceCollection, IConfiguration, Func<IServiceProvider, string[], DelegatingHandler>)`**, is emitted whenever any proxy `RequiresAuthorization`. It references only BCL types, adds no NuGet dependency, and has no default caller — uncalled it is simply an inert public method. Re-opening the typed client with `AddHttpClient<TClient, TImplementation>()` is **additive**: it appends to the same named client's `HttpMessageHandlerBuilderActions`. The duplicate typed-client registration this creates is identical to the first and harmless. Do **not** try to reconstruct the framework's internal client name string to avoid it.

## Cross-module contract: two metadata keys

A host-side module removes the default handler and wires its own. That handshake is **metadata, not text matching** — the previous implementation in `Intent.Blazor.Authentication` matched on the emitted string `"AddHttpMessageHandler"`, which would break the moment anything else added a handler to the same chain.

| Key                                                                | Set on                                                                   | Meaning                                                                                       |
| ------------------------------------------------------------------ | ------------------------------------------------------------------------ | --------------------------------------------------------------------------------------------- |
| `authorization-handler` (`AuthorizationHandlerMetadataKey`)        | each default `AddHttpMessageHandler` chain statement in `AddHttpClients` | "this statement is the default handler — a host that supplies its own removes it by this key" |
| `api-authorization-handler` (`ApiAuthorizationHandlerMetadataKey`) | the template's `CSharpFile`                                              | "`AddApiAuthorizationHandler` is emitted in this file"                                        |

**Why the second key exists, and why it is set in the constructor.** A consumer needs to know whether `AddApiAuthorizationHandler` was emitted _before_ deciding to call it. It cannot find out by inspecting the generated class: `CSharpFile.AddClass(name, configure)` does **not** run its `configure` callback until build time, so `file.Classes[0].Methods` is empty for the whole registration phase. (Verified against `Intent.Modules.Common.CSharp` — the class shell exists, its members do not.) Setting file-level metadata eagerly in the template constructor gives an order-independent signal that any factory extension can test at any point after template registration.

Both keys are part of this module's public contract. Renaming either needs a synchronised version bump on this module and on every module that reads them.

**Graceful degradation is by design.** An older `Intent.Blazor.HttpClients` sets neither key, so a newer consumer finds nothing, skips silently, and the application keeps its previous behaviour rather than emitting a call to a method that was never generated. This is why there is no version floor declared anywhere — a hard `<dependency>` would force this module to be installed into applications that have authentication but no service proxies.

## Decision: Modelers.UI 2.0, used only to reach the designer (2026-11-26)

5.0.0 moved the `Intent.Modelers.UI` dependency from 1.0.6 to 2.0.0-pre.0. The only thing this module takes from it is the `UserInterface` designer accessor, which it hands to the Service Proxies helpers (`GetServiceProxyModels`, `GetServiceProxyReferencedDtos`, …) so that proxies modelled in the User Interface designer are found. Those proxies are `Intent.Modelers.Types.ServiceProxies` elements, contributed by `Intent.Modelers.UI.ServiceProxies` (still a dependency here, since Modelers.UI 2.0 no longer installs it). No template code changed; the bump is major because the dependency forces every consumer's User Interface designer through the Modelers.UI 2.0 upgrade.

Two consequences to know:

- **Modelers.UI 2.0's own `Proxy` / `Proxy Operation` elements were not read by this port.** That is superseded by the decision below.
- **The supported client range is `[5.1.0-a, …)`, matching Modelers.UI 2.0's floor (2026-11-30).** The SDK alone would allow less: the Modelers.UI dependency forced `Intent.SoftwareFactory.SDK` from 3.9.0 to 3.11.0 (NU1605 otherwise), whose floor is 4.5.18. The range first rose only to 4.6.0. It was then raised to 5.1.0 with Modelers.UI's, because this module can't install anywhere Modelers.UI 2.0 can't (see that module's CONTEXT.md, "Supported client range"). The Software Factory refuses to run with a range below the SDK's floor but does not raise it for you; the range is hand-maintained in the `.imodspec`.

Verified on `CleanArchitecture.Comprehensive` (no Intent.Blazor) and `MudBlazor.ExampleApp` (full Blazor 3.0 stack): no change to any of this module's outputs after the upgrade.

## Decision: Modelers.UI 2.0 Proxies get their own client, both kinds (2026-11-27)

A `Proxy` is adapted by `Api/ModelersUiProxyModel` into the same two shapes the shared templates already generate from: `IServiceProxyModel` (the client) and `IServiceContractModel` (the interface). `ModelersUiProxyHelpers.GetAllServiceProxyModels` / `GetAllServiceContractModels` append them to the explicit and implicit proxies, and every registration that used to call the shared helpers now calls these. No template changed shape.

- **Backend-calling Proxy Operation:** uses the backend operation's `IHttpEndpointModel`, wrapped by `RenamedHttpEndpointModel` so the method carries the Proxy Operation's name. Only the name changes. The element stays the backend's because the DTO contracts and the request are built from it, which is the same scheme an explicit Service Proxy uses (`CreateParameterPerInput = true`).
- **HTTP Request Proxy Operation:** builds its own endpoint. `HttpEndpointModel` is `internal` to Metadata.WebApi, hence the local implementations. Parameter placement was a user decision: in the route if named there, otherwise query for scalars, and the body for one Contract or DTO on POST, PUT or PATCH; anything else is an `ElementException`. Route constraints are stripped (`{id:guid}` becomes `{id}`) because the template substitutes `{name}` literally. It is never secured: no Intent security model applies, and the WebAssembly handler is for the app's own APIs.
- **Contracts** resolve by Intent.Blazor's role (`Blazor.Client.Model.Definition`), a user decision that keeps the no-dependency invariant. It fails when Intent.Blazor isn't installed or the Contract is nested in a screen (Blazor emits those inside the code-behind), so `EnsureContractsAreGenerated` raises an `ElementException` naming the Contract at registration time rather than letting type resolution fail later.
- **Configuration:** an external Proxy's setting is `Urls:{ProxyName}`, defaulting to its Base URL with a trailing slash. Its operations live in the User Interface package, so the usual package-derived name would give every external Proxy the front end's own key. Mixing both kinds in one Proxy is rejected: one client, one base address.
- **No duplicate clients:** `GetImplicitHttpProxyEndpoints` (Contracts.Clients.Http.Shared) skips a Call Service Operation whose source is a Proxy Operation. The check is per call, so an operation also called directly still gets its implicit client. The shared file is compiled into Application.Contracts.Clients and AspNetCore.IntegrationTesting too, but neither passes the User Interface designer, the only place Proxy Operations exist, so their output can't change and they weren't versioned for it.
- **Calls to a Proxy Operation** from a Component Operation aren't generated by Intent.Blazor; it hands the body over (user decision: the AI writes it). It does inject the Proxy's client, resolving this module's ServiceContract template by its role (`Blazor.HttpClient.ServiceContract`) and the Proxy's id, so the role name and the interface model's `Id` being the Proxy's id are part of the contract with Intent.Blazor.
- **A backend-calling Proxy's URL comes from its endpoints, not the Proxy.** The Proxy lives in the front end's User Interface package, so `proxy.InternalElement.Package` is the front end and gave the front end's own address (E2E finding F27). `GetProxyUrl` takes the package from the first endpoint, which keeps the backend operation's element, as `GetApplicationName` already did for the key.
- **Verified at runtime (2026-11-27, E2E matrix E07):** a Standalone WebAssembly app with two backend-calling Proxies and one external Proxy, calling a separate Clean Architecture backend cross-origin. All three clients were generated and registered and built cleanly. The external Proxy's GET put its scalar on the query string, POST sent its Contract as the JSON body, and DELETE filled the route parameter. The backend-calling ones made GET, PUT and POST calls, with the method signatures taken from the backend endpoints. A backend-calling Proxy's `Urls:{application}` default was the front end's own address (finding F27); fixed the same day, and E07 regenerated with B00's address and with the Proxy clients injected into the screens that call them.

## Module Interactions

- **`Intent.Blazor.Authentication`** — the only current consumer of the contract above. It looks this template up by the string template id `Intent.Blazor.HttpClients.HttpClientConfiguration`; there is no project reference in either direction and there must not be one. It removes the `authorization-handler` statements and calls `AddApiAuthorizationHandler` once per host: the server passes a per-request `ServerAuthorizationMessageHandler`, the WebAssembly client passes the same `AuthorizationMessageHandler.ConfigureHandler(authorizedUrls:)` chain `AddHttpClients` used to build, so browser behaviour is unchanged.

## Verifying a change here

`dotnet build` proves nothing about generated output. The consumers that matter are the ones with **no** authentication module — `CleanArchitecture.Comprehensive` and `MinimalHostingModel` (authorized proxies, no auth module) must produce a **byte-identical** `HttpClientConfiguration.cs` with the inline `AuthorizationMessageHandler` intact.

> ⚠️ The MCP `patch_file` auto-formatter re-indents the contents of verbatim (`@"…"`) string literals anywhere in a file it touches, including ones far from the edit. In this template those literals **are** the generated output, so a stray reformat silently changes every consumer's generated file. Check `git diff` for whitespace-only changes inside string literals after any edit here.
