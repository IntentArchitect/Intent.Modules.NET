### Version 4.2.1

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Configuration.Abstractions` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `Microsoft.Extensions.Configuration.Binder` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `Microsoft.Extensions.DependencyInjection` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)

### Version 4.2.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Configuration.Abstractions` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
  - `Microsoft.Extensions.Configuration.Binder` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
  - `Microsoft.Extensions.DependencyInjection` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.1)

### Version 4.1.19

- Improvement: Added default Template Classification and Priorities.

### Version 4.1.18

- Improvement: Upgraded to properly leverage the newer `EmitOrPublish` API so as to be able support advanced Codebase Structure scenarios.

### Version 4.1.17

- Improvement: Updated NuGet package versions.

### Version 4.1.16

- Improvement: Made `AddInfrastructure` be `IntentMerge` by default, this is a better default with AI.

### Version 4.1.15

- Improvement: Updated NuGet package versions.

### Version 4.1.14

- Improvement: Updated NuGet package versions.

### Version 4.1.13

- Improvement: Documentation and ProjectUrl link added.

### Version 4.1.12

- Improvement: Updated NuGet package versions.

### Version 4.1.11

- Improvement: Updated NuGet package versions.

### Version 4.1.10

- Improvement: Updated NuGet package versions.

### Version 4.1.9

- Improvement: Updated NuGet package versions.

### Version 4.1.8

- Improvement: Updated NuGet package versions.

### Version 4.1.7

- Improvement: Updated NuGet package versions.

### Version 4.1.6

- Improvement: Updated `ServiceConfigurationRequest` and `ContainerRegistrationRequest` , don't process if they already handled.

### Version 4.1.5

- Improvement: Updated NuGet package versions.

### Version 4.1.4

- Improvement: Updated NuGet package versions.

### Version 4.1.3

- Improvement: Updated NuGet package versions.

### Version 4.1.2

- Improvement: Updated module NuGet packages infrastructure.

### Version 4.1.1

- Improvement: Updated NuGet packages to latest stables.

### Version 4.1.0

- Improvement: Upgraded module to support new 4.1 SDK features.

### Version 4.0.8

- Improvement: Updated to be compatible with .NET 8.

### Version 4.0.7

- Improvement: Updated nuget packages for .NET 8 framework readiness.

### Version 4.0.6

- Improvement: Added Nuget Dependency `Microsoft.Extensions.Configuration.Binder`.

### Version 4.0.5

- Fixed: Removed various compiler warnings.

### Version 4.0.4

- Fixed: Under certain circumstances the generated solution would not compile due to the `Microsoft.Extensions.DependencyInjection` NuGet package not being installed.

### Version 4.0.3

- Improvement: Updated dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 4.0.2

- Fixed: Added Nuget Dependency `Microsoft.Extensions.Configuration.Abstractions`.

### Version 4.0.1

- Fixed: Didn't take "requires namespaces" into account.

### Version 4.0.0

- New Feature: Upgraded Templates to use new Builder Pattern paradigm.

### Version 3.3.8

- Improvement: Dependency injection configuration now receives event updates from `ServiceConfigurationRequest` and not just from `ContainerRegistrationRequest`.
