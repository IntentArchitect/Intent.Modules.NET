### Version 2.1.1

- Improvement: Updated NuGet package versions:
  - `MassTransit` 9.2.6 → 9.3.0
  - `Swashbuckle.AspNetCore` 11.0.0 → 11.0.1

### Version 2.1.0

- Improvement: Updated NuGet package versions:
  - `FluentValidation` 12.1.1 → 12.2.0
  - `MassTransit` 9.1.2 → 9.2.6
  - `Swashbuckle.AspNetCore` 11.0.0 (net11.0, new); 10.2.3 → 10.3.1 (net9.0, net8.0)

### Version 2.0.2

- Fixed: Handler AI skills (re-scoped to the `AI.Context.Skills.Handler` role) were no longer suppressed on the Modular Monolith host, so the host regenerated bare skill files that contended with the enriched ones produced by the modules (shared output folder). The host now also suppresses the `AI.Context.Skills.Handler` role.
- Improvement: Updated NuGet package versions.

### Version 2.0.1

- Improvement: ModularMonolith.Host no longer outputs skills or instructions, leading to contention with ModularMonolith modules.

### Version 2.0.0

- Improvement: Updated to work with Microsoft.OpenApi (2.4.1) library version.
- Improvement: Supported module updates.

> ⚠️ NOTE The migration to Microsoft.OpenApi (2.4.1) includes API changes that may impact custom Swashbuckle Filters. Please review and update your filter implementations to ensure compatibility after upgrading.

### Version 1.0.12

- Improvement: Updated NuGet package versions.

### Version 1.0.11

- Improvement: Updated NuGet package versions.

### Version 1.0.10

- Improvement: Updated NuGet package versions.

### Version 1.0.9

- Improvement: Updated module documentation to use centralized documentation site.

### Version 1.0.8

- Improvement: Updated NuGet package versions.

### Version 1.0.7

- Improvement: Updated NuGet package versions.

### Version 1.0.6

- Improvement: Updated NuGet package versions.

### Version 1.0.5

- Improvement: Updated NuGet package versions.

### Version 1.0.4

- Improvement: Updated NuGet package versions.

### Version 1.0.3

- Improvement: Updated NuGet package versions.

### Version 1.0.2

- Improvement: Updated NuGet package versions.

### Version 1.0.1

- Initial Release
