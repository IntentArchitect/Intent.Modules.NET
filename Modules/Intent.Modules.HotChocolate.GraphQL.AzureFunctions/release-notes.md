### Version 2.1.1

- Improvement: Updated NuGet package versions:
  - `HotChocolate.AzureFunctions` 16.7.5 → 16.8.2 (net11.0, net10.0, net9.0, net8.0); 14.3.5 → 14.3.8 (net7.0, net6.0)

### Version 2.1.0

- Fixed: Applications failed at startup (`The object type Mutation has to at least define one field`) when every GraphQL mutation had no return type. The mutation type is now only registered when it has fields.
- Improvement: Updated NuGet package versions:
  - `HotChocolate.AzureFunctions` 16.4.0 → 16.7.5 (net10.0, net9.0, net8.0); 14.3.1 → 14.3.5 (net7.0, net6.0)

> ⚠️ **BREAKING CHANGES**
>
> This module update may change behaviour or cause compilation breaks in custom code you have written that relies on HotChocolate 16.7, which turns variable batching on by default and adds a member to IServerDiagnosticEvents. For details see the [HotChocolate 16.6 to 16.7 migration guide](https://chillicream.com/docs/hotchocolate/v16/migrating/migrate-from-16-6-to-16-7).

### Version 2.0.9

- Improvement: Updated NuGet package versions.

### Version 2.0.8

- Improvement: Updated module dependencies.

### Version 2.0.7

- Improvement: Updated NuGet package versions.

### Version 2.0.6

- Improvement: Updated NuGet package versions.

### Version 2.0.5

- Improvement: Updated NuGet package versions.

### Version 2.0.4

- Improvement: Updated NuGet package versions.

### Version 2.0.3

- Improvement: Updated NuGet package versions.

### Version 2.0.2

- Improvement: Updated NuGet package versions.

### Version 2.0.1

- Improvement: Updated NuGet package versions.

### Version 2.0.0

- Improvement: Migrated to using new `Intent.Metadata.Security` package.

### Version 1.0.3

- Improvement: Updated NuGet package versions.

### Version 1.0.2

- Improvement: Updated module NuGet packages infrastructure.

### Version 1.0.1

- Improvement: Updated NuGet packages to latest stables.

### Version 1.0.0

- Initial Release
