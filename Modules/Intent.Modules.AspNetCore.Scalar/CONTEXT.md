# Context: Intent.AspNetCore.Scalar

## Purpose

Configures `Microsoft.AspNetCore.OpenApi` document generation and the Scalar API reference UI for an ASP.NET Core app, including the security schemes and the document/operation transformers the generated endpoints need.

## Architectural Decisions

- **HTTP `QUERY` is described as OpenAPI 3.2 (since 1.1.0).** OpenAPI 3.1 has no `query` operation, so `QUERY` endpoints can only appear in a 3.2 document. `Microsoft.AspNetCore.OpenApi` on .NET 10 still drops them, so `HttpQueryDocumentTransformer` builds the `QUERY` operations from the API descriptions itself, and `UseHttpQueryOpenApi` answers `/openapi/{documentName}.json`: it serializes the document as 3.1 and rewrites the version to 3.2, which Scalar 2.18.7 reads and sends. Proven in the HttpQuery spike before templating.
- **On Microsoft.OpenApi 3.x (.NET 11) no `QUERY` support is generated (since 1.1.0).** `Microsoft.AspNetCore.OpenApi` 11 defaults `OpenApiOptions.OpenApiVersion` to 3.2 and describes `QUERY` actions itself (body, responses, XML-doc summary), so `HttpQueryHelper.NeedsHttpQueryOpenApi` is false whenever `MicrosoftOpenApiVersion.IsV3` is true: no transformer, no `UseHttpQueryOpenApi`.
  - Rejected: carrying the .NET 10 relabel to .NET 11. Microsoft.OpenApi 3.x's `SerializeAsV31` writes `QUERY` as `x-oai-additionalOperations.QUERY`, so the relabelled document claimed 3.2.0 without a native `query` operation. The `Scalar.NET11.Bearer` runtime tests caught it.
  - Rejected: keeping the transformer on 3.x. A spike without it produced the same native `query` operation from the framework alone.
- **Everything `QUERY` is gated on .NET 10 and on any operation using `QUERY`** (`HttpQueryHelper.NeedsHttpQueryOpenApi`), so other apps see no diff. On earlier targets the `QUERY` endpoints still work; they are just not documented.
- **`UseHttpQueryOpenApi` is registered with an `ApplicationBuilderRegistrationRequest` at priority -2**, emitted from `OnAfterTemplateRegistrations` through the host's own startup template (`EmitOrPublish`), so only that host receives it (since 1.1.1; before that it was published application-wide). That lands it after `UseAuthorization` (-5) and before `MapOpenApi`, and Serilog's try-block wrapping moves it along with the rest.
  - Rejected: `StartupFile.AddAppConfiguration<CSharpStatement>(..., priority: -2)` in an `OnBuild` at 100. It placed the line correctly but left a stray blank line before `MapControllers` in apps without Serilog.
  - Rejected: the string overload of `AddAppConfiguration`, which drops the priority and lands after the endpoints.
- **The Microsoft.OpenApi 3.x code shape follows the package version, not the framework (since 1.1.0).** `Microsoft.AspNetCore.OpenApi` 11 depends on `Microsoft.OpenApi` 3.x, where content values are `IOpenApiMediaType` with a read-only `Schema`. `MicrosoftOpenApiVersion.IsV3` checks the resolved `Microsoft.AspNetCore.OpenApi` major (>= 11), so the generated code moves together with the NuGet entry, including when a version is locked. The 3.x shape pattern-matches to the concrete `OpenApiMediaType` before setting `Schema`, and casts to `IOpenApiMediaType` where a dictionary is built.
  - Rejected: a second `GetMaxNetAppVersion() >= 11` check, which would drift from the package actually installed.
- **Every ASP.NET Core host is configured separately (since 1.1.1).** `ScalarStartupConfigurationExtension` loops over every `IAppStartupTemplate` in a `Microsoft.NET.Sdk.Web` project and pairs it with the `OpenApiConfiguration` instance in the **same project**. A host without one is skipped with a warning. This follows `Intent.AspNetCore.Swashbuckle`'s `SwashbuckleStartupConfigurationExtension`. Multi-host apps were the trigger: a prototype with `Api` and `Api.Public` hosts failed on single-instance lookups.
  - Rejected: `outputTarget.FindTemplateInstance(id)` (accessibility-scoped). When no project references are modelled, the engine treats every output target as accessible to every other (`OutputTargets.IsAccessibleTo` returns true when there are no references), so both hosts' configurations match and the lookup throws. The repro in `Scalar.NET10.Bearer` hit exactly that.
- **The `scalar/v1` launch URL is emitted per host (since 1.1.1)** with `OutputTarget.EmitDefaultLaunchUrlPathRequest`, as Swashbuckle does. Each `launchSettings.json` accepts only one launch URL, and the old application-wide publish set it in every web host, including hosts without Scalar. The old double publish (also in `OnBeforeTemplateExecution`) sat in an empty `try/catch` that hid exactly that error, so it is gone.
  - Trade-off accepted (developer decision): `Intent.AspNetCore.Docker`'s Dockerfile template listens only on the application `EventDispatcher`, so new Docker launch profiles no longer get `/scalar/v1`. Existing `launchSettings.json` files are not rewritten, so existing apps see no change.
  - Swashbuckle has the same gap, but not by design. Docker was changed in 2023 (`5400d5cc62e`) to pick up Swashbuckle's application-wide launch URL. Swashbuckle's multi-host change in 2025 (`79a47f59bcd`) switched it to `Emit`, and Docker was never updated to listen per project. The fix belongs in Docker: subscribe with `OutputTarget.On<DefaultLaunchUrlPathRequest>`, as the `launchSettings.json` template does. That restores the URL for both modules, scoped to the right host.
  - This needs `Intent.Modules.Common.CSharp` 3.10.10 for `EmitDefaultLaunchUrlPathRequest` and `HasMicrosoftNetSdkWeb`, which pulled `Intent.Modules.Common` 3.11.0 and SDK 3.14.0. These are Swashbuckle's set.

## Invariants & Constraints

- `Scalar.AspNetCore` must stay at 2.18.7 or later; earlier versions cannot send `QUERY` requests.
- The `HttpQueryDocumentTransformer` template must add the `Microsoft.AspNetCore.Routing` using itself; apps without implicit usings (FastEndpointsTest) fail without it.

## Module Interactions

- **Intent.AspNetCore.Controllers / Intent.FastEndpoints** — produce the `QUERY` endpoints this module describes. The transformer reads endpoint metadata, so it works for both.
- **Intent.Metadata.WebApi** — the `QUERY` verb needs 4.8.0-pre.0 or later.
- **Intent.AspNetCore.Versioning** — its `ApiVersionSwaggerGenOptions` template is switched off (`CanRun = false`) in every host, because it targets Swashbuckle.
- **Intent.AspNetCore.Docker** — gets no launch URL from this module since 1.1.1; see the launch URL decision.
