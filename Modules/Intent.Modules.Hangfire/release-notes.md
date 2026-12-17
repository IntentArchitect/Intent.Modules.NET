### Version 1.2.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Data.SqlClient` 7.1.1 → 8.0.0 (net11.0, net10.0); 7.1.1 → 7.1.2 (net9.0, net8.0, net7.0, net6.0)
- Improvement: .NET 10 and later projects using SQL Server storage also reference `Microsoft.Bcl.Cryptography` 10.0.16 (11.0.1 on .NET 11) directly, so `Microsoft.Data.SqlClient` 8 does not resolve the 10.0.15 covered by [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg).

> ⚠️ **BREAKING CHANGES**
>
> Applications on .NET 10 or later move to Microsoft.Data.SqlClient 8, which changes connection behaviour: pool waits now count against the connect timeout, `MultiSubnetFailover` defaults to true, SQL Server 2005 is no longer supported and Azure.Identity 1.21.0 or later is required. For details see the [Microsoft.Data.SqlClient 8.0 release notes](https://github.com/dotnet/SqlClient/blob/main/release-notes/8.0/8.0.0.md).

### Version 1.1.0

- Fixed: A Hangfire Job linked to a command did not compile when `Intent.Application.Mediator` was installed instead of MediatR; it now injects `Mediator.ISender`.
- Improvement: Updated NuGet package versions:
  - `Hangfire.AspNetCore` 1.8.23 → 1.8.25
  - `Hangfire.Core` 1.8.23 → 1.8.25
  - `Hangfire.SqlServer` 1.8.23 → 1.8.25
  - `Microsoft.Data.SqlClient` 7.0.2 → 7.1.1

### Version 1.0.13

- Improvement: Added default Template Classification and Priorities.

### Version 1.0.12

- Improvement: Updated NuGet package versions.

### Version 1.0.11

- Fixed: Issue where default Dashbaord Auth Filter was using older `ICurrentUserService` implementation

### Version 1.0.10

- Fixed: Minimum client version.

### Version 1.0.9

- Improvement: Updated NuGet package versions.

### Version 1.0.8

- Improvement: Updated module documentation to use centralized documentation site.

### Version 1.0.7

- Improvement: Updated NuGet package versions.

### Version 1.0.6

- Improvement: Updated NuGet package versions.

### Version 1.0.5

- Improvement: Updated NuGet package versions.

### Version 1.0.4

- Improvement: Methods with no auto-implementation will now generate with an `IntentManaged` Body mode of Merge and their `throw new NotImplemented()` statements have been commented with [IntentInitialGen to prevent them from returning when deleted](https://docs.intentarchitect.com/articles/application-development/code-management/code-management-csharp/code-management-csharp.html#the--intentinitialgen-instruction). (Note: A side effect of this improvement is that entries may appear in the Customizations tab of the Software Factory or existing entries may no longer be approved and they will need to reviewed).

### Version 1.0.3

- Improvement: Added stereotype descriptions in preperation for Intent Architect 4.5. 
- Improvement: Updated NuGet package versions.

### Version 1.0.2

- Improvement: Updated NuGet package versions.

### Version 1.0.1

- Improvement: Updated NuGet package versions.

### Version 1.0.0

- Improvement: Included module help topic.
- Improvement: Updated NuGet package versions.
- New Feature: Module release.
