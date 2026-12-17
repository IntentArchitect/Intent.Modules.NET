### Version 6.1.2

- Improvement: Generated `HideRouteParametersFromBodyOperationFilter` and `TypeSchemaFilter` compile against Swashbuckle.AspNetCore 11 even when the .NET 10 package stays 10.2.3. `TypeSchemaFilter` still writes the TimeSpan and DateOnly samples into the default Swagger document on Swashbuckle 10. A .NET 10 `QUERY` app that later loads Swashbuckle 11 keeps the native `query` operation.
- Improvement: Updated NuGet package versions:
  - `Swashbuckle.AspNetCore` 11.0.0 → 11.0.1

### Version 6.1.1

- Fixed: With Microsoft.OpenApi 2.4.1 or later, `HideRouteParametersFromBodyOperationFilter` no longer generates redundant null-forgiving operators (`!`) that SonarAnalyzer rule S8969 reports, which failed builds with warnings treated as errors.

### Version 6.1.0

- New Feature: On .NET 10, `QUERY` operations appear in the Swagger document, which is served as OpenAPI 3.2, and Swagger UI can send them.
- Improvement: Added .NET 11 support. `Swashbuckle.AspNetCore` 11 describes `QUERY` operations itself and is set to write OpenAPI 3.2, and the generated filters use the `Microsoft.OpenApi` 3.x API it brings in, without obsolete-member warnings.
- Improvement: Updated NuGet package versions:
  - `Swashbuckle.AspNetCore` 11.0.0 (net11.0, new); 10.2.3 → 10.3.1 (net9.0, net8.0)

### Version 6.0.5

- Improvement: Added default Template Classification and Priorities.

### Version 6.0.4

- Improvement: Upgraded to properly leverage the newer `EmitOrPublish` API so as to be able support advanced Codebase Structure scenarios.

### Version 6.0.3

- Improvement: Updated NuGet package versions.
- Fixed: `HideRouteParametersFromBodyOperationFilter` no longer mutates the shared, cached schema for a DTO referenced by multiple operations. The filter now clones the schema per-operation before removing route-bound properties, so operations that do not have a matching route parameter keep the full request body schema.
- Fixed: `TypeSchemaFilter` no longer wraps the `TimeSpan`/`DateOnly` OpenAPI `example` value in an extra JSON object on .NET 8+. The example is now emitted as a plain string (e.g. `"00:00:00"`), matching the documented OpenAPI schema shape.

### Version 6.0.2

- Fixed an issue in `HideRouteParametersFromBodyOperationFilter` where omitted non-nullable string properties could cause ASP.NET model validation failures in certain request scenarios. Updated route-body parameter reconciliation behavior for string properties to preserve compatibility with common document database and user-supplied identifier patterns.

### Version 6.0.1

- Improvement: Updated module dependencies.

### Version 6.0.0

- Improvement: Updated to work with Microsoft.OpenApi (2.4.1) library version.

> ⚠️ NOTE The migration to Microsoft.OpenApi (2.4.1) includes API changes that may impact custom Swashbuckle Filters. Please review and update your filter implementations to ensure compatibility after upgrading.

### Version 5.2.3

- Improvement: Added `HideRouteParametersFromBodyOperationFilter` operation filter that automatically removes properties from request body schemas when they are already defined as route parameters, preventing duplicate documentation of parameters that are supplied via the URL.

### Version 5.2.2

- Improvement: Comments in the Domain Model are now included in the generated Swagger documentation when XML comments are enabled for the Domain project.

### Version 5.2.1

- Improvement: Updated module documentation to use centralized documentation site.

### Version 5.2.0

- Improvement: Updated NuGet package versions.
- Fixed: Schema identifier generation to ensure generated swagger schema is OpenAPI compliant.

> ⚠️ NOTE
>
> Nested types will be separated by `.` and no longer `_` (you can override this in code if you need to).
>
> When using simple schema identifiers, generic types will use `Of` and `And` to separate generic types and parameters. When using full-namespace identifiers, the identifier will use `_Of_` and `_And_` to separate generic types and parameters.

### Version 5.1.11

- Improvement: Updated NuGet package versions.

### Version 5.1.10

- Improvement: Updated NuGet package versions.

### Version 5.1.9

- Improvement: Updated NuGet package versions.

### Version 5.1.8

- Improvement: Updated NuGet package versions.

### Version 5.1.7

- Improvement: Updated NuGet package versions.

### Version 5.1.6

- Improvement: Updated NuGet package versions.

### Version 5.1.5

- Improvement: Included module help topic.

### Version 5.1.4

- Fixed: `[app].UseEndpoints(..)` will now be called before `.UseEndpoints(...)` during application startup to ensure still works when MVC is installed.
- Improvement: Updated NuGet package versions.

### Version 5.1.3

- Improvement: Aligned `ISchemaFilter` implementation parameter names with the interface declaration.

### Version 5.1.2

- Improvement: Small updated to more align code styling with best practices

### Version 5.1.1

- Fixed: `TypeSchemaFilterExtension` class moved from `Intent.AspNetCore.Controllers` to `Intent.AspNetCore.Swashbuckle` module where it belongs as other hosting infrastructure using Swashbuckle can also benefit from it.

### Version 5.1.0

- Improvement: Default Model Rendering now uses the `Example` setting, offering a friendlier representation the payload structure.

### Version 5.0.4

- Improvement: Updated module NuGet packages infrastructure.

### Version 5.0.3

- Improvement: Updated NuGet packages to latest stables.

### Version 5.0.2

- Improvement: Updated Interoperable dependency versions.

### Version 5.0.1

- Improvement: Upgraded module to support new 4.1 SDK features.

### Version 5.0.0

- Improvement: Updated to support use of top-level statements and minimal hosting model improvements introduced in [`Intent.AspNetCore` version 6.0.0](https://github.com/IntentArchitect/Intent.Modules.NET/blob/development/Modules/Intent.Modules.AspNetCore/release-notes.md#version-600).

### Version 4.0.9

- Improvement: All non-nullable properties can now be marked as such and specified as mandatory in the generated `swagger.json` file by enabling the _Mark non-nullable fields as required_ application setting (thank you to [@shainegordon](https://github.com/shainegordon) for their [PR](https://github.com/IntentArchitect/Intent.Modules.NET/pull/4) for this).
- Improvement: It is now possible to opt-in to using simple schema identifiers as opposed to the current default of "fully qualified identifiers" by enabling the _Use simple schema identifiers_ application setting (thank you to [@shainegordon](https://github.com/shainegordon) for their [PR](https://github.com/IntentArchitect/Intent.Modules.NET/pull/4) for this).

### Version 4.0.8

- Improvement: XML comments if generated will be now applied, see [here](https://github.com/IntentArchitect/Intent.Modules.NET/tree/development/Modules/Intent.Modules.AspNetCore.Swashbuckle/README.md#xml-comments) for more information.

### Version 4.0.4

- Fixed: Multiple `options.DefaultModelsExpandDepth(...)` lines were being generated.
- Fixed: `app.UseSwagger()` would needlessly add the options parameter with an empty statement block.

### Version 4.0.3

- Change: Swagger Generation using full Type names in schema, to avoid naming conflicts.

### Version 4.0.1

- Fixed: Swagger UI misconfigured for JWT Bearer auth.

### Version 4.0.0

- New: Moved configuration from `appsettings.json` to code configuration.
- New: Upgraded Templates to use new Builder Pattern paradigm.
