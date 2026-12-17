### Version 1.4.0

- Improvement: Updated NuGet package versions:
  - `FastEndpoints` 8.3.0 → 9.0.0
  - `FastEndpoints.AspVersioning` 8.3.0 → 9.0.0
  - `FastEndpoints.Attributes` 8.3.0 → 9.0.0

> ⚠️ **BREAKING CHANGES**
>
> This module update may cause compilation breaks if you have written custom code which uses FastEndpoints features changed in v9 (overriding `Group.Configure()`, assigning `ProblemDetails.Errors`, `Void` in a `class` constraint). Any generated code will be compliant. For details see the [FastEndpoints v9 release notes](https://github.com/FastEndpoints/FastEndpoints/releases/tag/v9.0).

### Version 1.3.2

- Improvement: Endpoints for Commands, Queries and Service Operations whose parameters or return types are a Domain `Data Contract` now generate the Data Contract's type, with a `using` for its namespace.

### Version 1.3.1

- Fixed: A GET or QUERY endpoint with no return type now documents 204 No Content (previously 200) in its response annotations, matching what it returns.

### Version 1.3.0

- New Feature: Operations modelled with the HTTP `QUERY` verb generate endpoints that call `Query(...)` and respond like `GET` operations.
- Improvement: Updated NuGet package versions:
  - `FastEndpoints` 8.2.0 → 8.3.0
  - `FastEndpoints.AspVersioning` 8.2.0 → 8.3.0
  - `FastEndpoints.Attributes` 8.2.0 → 8.3.0

> ⚠️ **BREAKING CHANGES**
>
> This module update may change behaviour or cause compilation breaks in custom code you have written that relies on FastEndpoints 8.3, where nested collections in complex [FromForm] and [FromQuery] binding now throw. For details see the [FastEndpoints v8.3 release notes](https://github.com/FastEndpoints/FastEndpoints/releases/tag/v8.3).

### Version 1.2.1

- Improvement: Updated NuGet package versions.

### Version 1.2.0

- Improvement: Additional checks added to ensure compatibile Intent Swashbuckle module used.
- Fixed: Swagger generation file not output when SwashBuckle module not installed

### Version 1.1.1

- Fixed: When DTOs were set to `record` it would fail to run in SF.

### Version 1.1.0

- Improvement: Updated to work with Microsoft.OpenApi (2.4.1 and up) library version.
- Improvement: Supported module updates.

### Version 1.0.11

- Improvement: Updated NuGet package versions.

### Version 1.0.10

- Improvement: Updated NuGet package versions.

### Version 1.0.9

- Improvement: Updated module documentation to use centralized documentation site.

### Version 1.0.8

- Improvement: Internal refactoring.

### Version 1.0.7

- Improvement: Updated NuGet package versions.

### Version 1.0.6

- Improvement: Updated NuGet package versions.

### Version 1.0.5

- Improvement: Updated NuGet package versions.
- Fixed: CanRun behaviour to allow disabling template from other modules.

### Version 1.0.4

- Fixed: Full route is now used on the template
- Fixed: When using versioning, the correct version is now applied to the endpoint


### Version 1.0.3

- Improvement: Updated NuGet package versions.

### Version 1.0.2

- Improvement: Updated NuGet package versions.
- Improvement: Changed `FromQueryParams` to `FromQuery` in-line with NuGet package changes.

### Version 1.0.1

- Improvement: `Roles` and `Policies` will now used constants instead of strings, if they are available.

### Version 1.0.0

- Improvement: Included module help topic.
- Improvement: Updated NuGet package versions.
- New Feature: FastEndpoints is a developer friendly alternative to Minimal APIs & MVC. Uninstall `Intent.AspNetCore.Controllers` if you prefer going with this solution.
