### Version 4.3.1

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Configuration.EnvironmentVariables` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `Microsoft.Extensions.Configuration.FileExtensions` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `Microsoft.Extensions.Configuration.Json` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `Microsoft.Extensions.Configuration.UserSecrets` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)

### Version 4.3.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Configuration.EnvironmentVariables` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
  - `Microsoft.Extensions.Configuration.FileExtensions` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
  - `Microsoft.Extensions.Configuration.Json` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.1, netstandard2.0)
  - `Microsoft.Extensions.Configuration.UserSecrets` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
- Improvement: Now requires Intent Architect 5.1.0 or later, the minimum its `Intent.EntityFrameworkCore` dependency already needs.

### Version 4.2.19

- Fixed: Updated for `Intent.Modules.EntityFrameworkCore`'s new `Default Connection String Name` module setting — the generated design-time factory's fallback connection string name now respects the setting instead of always assuming `DefaultConnection`.

### Version 4.2.18

- Improvement: Updated NuGet package versions.

### Version 4.2.17

- Fixed: Minimum client version.

### Version 4.2.16

- Improvement: Updated NuGet package versions.

### Version 4.2.15

- Improvement: Updated NuGet package versions.

### Version 4.2.14

- Improvement: Updated module documentation to use centralized documentation site.

### Version 4.2.13

- Improvement: Updated NuGet package versions.

### Version 4.2.12

- Improvement: Updated NuGet package versions.

### Version 4.2.11

- Improvement: Updated NuGet package versions.
- Fixed: Prevent migration script generation for In-Memory database setting.

### Version 4.2.10

- Improvement: Updated NuGet package versions.

### Version 4.2.9

- Improvement: Updated NuGet package versions.

### Version 4.2.8

- Improvement: Updated NuGet package versions.

### Version 4.2.7

- Improvement: Updated NuGet package versions.

### Version 4.2.6

- Improvement: Updated NuGet package versions.

### Version 4.2.5

- Fixed: Increase the execution order of the `AfterBuild` of `DesignTimeDbContextFactoryTemplatePartial` so that the context parameters sync correctly.

### Version 4.2.4

- Improvement: Included module help topic.

### Version 4.2.3

- Improvement: Updated module icon
- Improvement: Updated NuGet package versions.

### Version 4.2.2

- Improvement: Updated module NuGet packages infrastructure.

### Version 4.2.1

- Improvement: Updated NuGet packages to latest stables.

### Version 4.2.0

- Improvement: Added support for Oracle db configurations.
- Improvement: Only installs when ApplicationDbContext is present.

### Version 4.1.0

- Improvement: Upgraded module to support new 4.1 SDK features.

### Version 4.0.7

- Improvement: Updated to be compatible with .NET 8.
- Improvement: Extended ConfigurationBuilder to additionally load settings from environment variables, or user secrets. (with thanks to [@shainegordon](https://github.com/shainegordon) for their [PR](https://github.com/IntentArchitect/Intent.Modules.NET/pull/13) for this).


### Version 4.0.6

- Improvement: Now listens for `DbMigrationsReadMeCreatedEvent` and mutates the MIGRATION_README file instead of generating its own DESIGN_TIME_MIGRATION_README.
- Improvement: Automatically adds `null` parameters to instantiating the `ApplicationDbContext` where the constructor expects arguments to be supplied which got introduced by Intent Architect modules.

### Version 4.0.5

- Improvement: Module updates.

### Version 4.0.4

- Fixed: The DbContext can be created dynamically.

### Version 4.0.3

- Improvement: Updated dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 4.0.2

- Improvement: Updated supported client version to [3.4.0-pre.0, 5.0.0).

### Version 4.0.1

- Improvement: Added support for MySQL as DB provider.

### Version 4.0.0

- New Feature: Added ability to still run EF Core migration scripts when your startup application is hindering you to do so.

