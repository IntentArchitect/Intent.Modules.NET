### Version 1.1.2

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.OpenApi` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Scalar.AspNetCore` 2.20.0 → 3.5.0 (net11.0, net10.0); 2.20.0 → 2.21.0 (net9.0, net8.0)

### Version 1.1.1

- Fixed: Applications with more than one ASP.NET Core host project no longer stop the Software Factory with "More than one instance of template ... was found". Each host that has its own `Intent.AspNetCore.Scalar.OpenApiConfiguration` Template Output is configured from that output, including its `UseHttpQueryOpenApi` call and its `scalar/v1` launch URL. A host without one is skipped and a warning is logged.
- Improvement: The `scalar/v1` launch URL is now set only in the `launchSettings.json` of the host project that exposes Scalar. `Intent.AspNetCore.Docker` does not yet receive launch URLs set this way, so new projects' Docker launch profiles no longer open `scalar/v1`. `Intent.AspNetCore.Swashbuckle` has the same limitation with `swagger`.
- Improvement: Requires `Intent.Common` 3.11.0 and `Intent.Common.CSharp` 3.10.10 or later.

### Version 1.1.0

- New Feature: On .NET 10, `QUERY` operations appear in the OpenAPI document, which is served as OpenAPI 3.2 so Scalar can show and send them.
- Improvement: Added .NET 11 support. `Microsoft.AspNetCore.OpenApi` 11 writes OpenAPI 3.2 and describes `QUERY` operations itself, so no `QUERY` support is generated there, and the generated transformers use the `Microsoft.OpenApi` 3.x API it brings in.
- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.OpenApi` 11.0.0 (net11.0, new); 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Scalar.AspNetCore` 2.16.11 → 2.20.0

### Version 1.0.10

- Improvement: Updated NuGet package versions.
- Fixed: `HideRouteParametersFromBodyOperationTransformer` now correctly removes route-bound properties from request bodies that are references to shared component DTOs on both .NET 9 and .NET 10+. Previously .NET 9 skipped referenced schemas entirely, and .NET 10+ failed to resolve `OpenApiSchemaReference` bodies; the transformer now resolves the reference (via `RecursiveTarget` on .NET 10+) and mutates a clone, leaving the shared component schema intact for other operations.

### Version 1.0.9

- Fixed an issue in `HideRouteParametersFromBodyOperationTransformer` where omitted non-nullable string properties could cause ASP.NET model validation failures in certain request scenarios. Updated route-body parameter reconciliation behavior for string properties to preserve compatibility with common document database and user-supplied identifier patterns.

### Version 1.0.8

- Improvement: Added OAuth 2.0 Authorization Code authentication support to OpenAPI security document generation for Scalar.
- Improvement: Added automatic `appsettings.json` scaffolding for OIDC settings under `OpenApi:Oidc` for OAuth flows.
- Improvement: Updated module documentation to include Authorization Code configuration details and corrected Scalar migration URL examples.

### Version 1.0.7

- Improvement: Added `HideRouteParametersFromBodyOperationTransformer` operation transformer that automatically removes properties from request body schemas when they are already defined as route parameters, preventing duplicate documentation of parameters that are supplied via the URL.

### Version 1.0.6

- Improvement: Updated NuGet package versions.

### Version 1.0.5

- Improvement: Compatibility added for `Microsoft.AspNetCore.OpenApi` versions 10 and greater applied conditionally depending on the target framework of the project.

### Version 1.0.4

- Improvement: Updated module documentation to use centralized documentation site.

### Version 1.0.3

- Improvement: Updated NuGet package versions.
- Fixed: Aligned with `Intent.AspNetCore.Swashbuckle` so that Schema identifier generation to ensure generated swagger schema is OpenAPI compliant.

### Version 1.0.2

- Improvement: Updated NuGet package versions.

> ⚠️ NOTE
>
> When using simple schema identifiers, generic types will use `Of` and `And` to separate generic types and parameters. When using full-namespace identifiers, the identifier will use `_Of_` and `_And_` to separate generic types and parameters.

### Version 1.0.1

- Improvement: Updated NuGet package versions.

### Version 1.0.0

Initial Release
