### Version 1.1.1

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.OData` 9.5.0 → 9.7.0 (net11.0, net10.0, net9.0, net8.0); 8.3.1 → 8.4.0 (net7.0, net6.0)

### Version 1.1.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.OData` 9.4.1 → 9.5.0 (net8.0); 7.7.9 → 7.8.1 (netstandard2.0)
- Fixed: The Software Factory no longer fails with "More than one instance" when the application has more than one host. OData query support and its Swagger filter are now added to each host that has controllers.

### Version 1.0.20

- Fixed: Minimum client version.

### Version 1.0.19

- Improvement: Updated to work with Microsoft.OpenApi (2.4.1 and up) library version.

### Version 1.0.18

- Improvement: Updated NuGet package versions.

### Version 1.0.17

- Improvement: Updated module documentation to use centralized documentation site.

### Version 1.0.16

- Improvement: Updated topic documentation format.

### Version 1.0.15

- Improvement: Updated NuGet package versions.

### Version 1.0.14

- Improvement: Updated NuGet package versions.

### Version 1.0.13

- Improvement: Updated NuGet package versions.

### Version 1.0.12

- Improvement: Added stereotype descriptions in preperation for Intent Architect 4.5.
- Improvement: Updated NuGet package versions.

### Version 1.0.11

- Improvement: Updated NuGet package versions.

### Version 1.0.10

- Improvement: Updated NuGet package versions.

### Version 1.0.9

- Improvement: Included module help topic.

### Version 1.0.8

- Improvement: Updated NuGet package versions.

### Version 1.0.7

- Improvement: Improved code quality by making `ValidateODataOptions` static and updating `Array.Any` to `Array.Exists` in `ODataQueryFilter`
- Improvement: Cancellation token forwarded onto the `ToListAsync` methods

### Version 1.0.6

- Improvement: Updated module NuGet packages infrastructure.

### Version 1.0.5

- Fixed: Startup configuration update due to changes introduced in `Intent.AspNetCore` module.
- Improvement: Updated NuGet packages to latest stables.

### Version 1.0.4

- Improvement: Added support for CosmosDb as the persistence store.

### Version 1.0.3

- Improvement: Updated Interoperable dependency versions.

### Version 1.0.2

- Improvement: Upgraded module to support new 4.1 SDK features.

### Version 1.0.0

- New Feature: OData query module.
