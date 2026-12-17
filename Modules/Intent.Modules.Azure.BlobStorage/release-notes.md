### Version 3.6.1

- Improvement: Updated NuGet package versions:
  - `Azure.Storage.Blobs` 12.30.1 → 12.30.2
- Fixed: The generated `AzureBlobStorage` no longer produces `CS8604` (possible null reference argument) in projects with nullable reference types enabled. The `AzureBlobStorageServiceUri` and `AzureBlobStorage` settings are now checked when the client is created, and a missing one throws an `InvalidOperationException` naming the key, instead of a `NullReferenceException` or `ArgumentNullException` from the Azure SDK.

### Version 3.6.0

- Improvement: Updated NuGet package versions:
  - `Azure.Storage.Blobs` 12.29.1 → 12.30.1

### Version 3.5.0

- New Feature: Added `Authentication Methods` module setting to support Managed Identity authentication via `DefaultAzureCredential`, alongside the existing connection string.
- Improvement: Selecting both `Key-based` and `Managed Identity` in `Authentication Methods` now generates a runtime switch (via the new `AzureBlobStorageAuthenticationMethod` app setting) instead of the client silently only using Managed Identity.

### Version 3.4.13

- Improvement: Updated NuGet package versions.

### Version 3.4.12

- Improvement: Updated NuGet package versions.

### Version 3.4.11

- Improvement: Updated module documentation to use centralized documentation site.

### Version 3.4.10

- Improvement: Updated NuGet package versions.

### Version 3.4.9

- Improvement: Updated NuGet package versions.

### Version 3.4.8

- Improvement: Updated NuGet package versions.

### Version 3.4.7

- Improvement: Updated NuGet package versions.

### Version 3.4.6

- Improvement: Updated NuGet package versions.

### Version 3.4.5

- Improvement: Included module help topic.

### Version 3.4.4

- Improvement: Updated NuGet package versions.

### Version 3.4.3

- Improvement: Updated module NuGet packages infrastructure.

### Version 3.4.2

- Improvement: Updated NuGet packages to latest stables.

### Version 3.4.1

- Improvement: Updated `BlobStorageExtensions` with more `ConfigureAwait` configurations.
- Improvement: Updated module project to .NET 8.

### Version 3.4.0

- Improvement: Upgraded module to support new 4.1 SDK features.

### Version 3.3.2

- Improvement: Updated dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.
- Improvement: Normalized methods to have `Async` suffix.

### Version 3.3.1

- Improvement: Updated supported client version to [3.2.0, 5.0.0).

### Version 3.3.0

- New Feature: Client used to perform Upload, Download and Delete request against Azure Storage Accounts for Blob containers.
- Note: To use, inject `IBlobStorage` interface.
