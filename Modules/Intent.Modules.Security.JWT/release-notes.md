### Version 4.4.2

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
- Fixed: .NET 10 and later projects now reference `Microsoft.Bcl.Cryptography` 10.0.16 (11.0.1 on .NET 11) directly, so the 10.0.2 that `JwtBearer` pulls in through `Microsoft.IdentityModel`, covered by [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), no longer resolves.
- Fixed: `CurrentUserService.GetAsync()` now returns `null` for an anonymous request. It returned a user with a `null` `Id`, because an anonymous request still has an (unauthenticated) `HttpContext.User`, so the `[Authorize]` check on commands, queries and messages (MediatR, Mediator and Wolverine) let anonymous callers through when no roles or policies were listed.

### Version 4.4.1

- Improvement: Removed the registration for the deprecated `IdentityModel` NuGet package, superseded by `Duende.IdentityModel`; projects that still reference `IdentityModel` continue to have it removed.

### Version 4.4.0

- Improvement: Updated NuGet package versions:
  - `Duende.IdentityModel` 7.0.0 → 7.1.0
  - `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0); 2.3.11 → 2.3.14 (netstandard2.0)
- Improvement: Added .NET 11 NuGet package versions.

### Version 4.3.12

- Fixed: `ApplicationSecurityConfiguration.cs` no longer emits an unused `using Microsoft.IdentityModel.Tokens;` when the `JWT Bearer Authentication Type` setting is `Oidc` (the default) — `TokenValidationParameters`/`SymmetricSecurityKey` from that namespace are only referenced in the `Manual` branch, so the using is now introduced there only.

### Version 4.3.11

- Fixed: Software Factory could generate duplicate members in the current user service implementation when another module (e.g. `Intent.Security.MSAL`) also wired up current user support. The shared registration logic now checks for existing members before adding them.

### Version 4.3.10

- Improvement: Upgraded to properly leverage the newer `EmitOrPublish` API so as to be able support advanced Codebase Structure scenarios.

### Version 4.3.9

- Improvement: Updated NuGet package versions.

### Version 4.3.8

- Fixed: Minimum client version.

### Version 4.3.7

- Improvement: Updated NuGet package versions.

### Version 4.3.6

- Improvement: Updated NuGet package versions.

### Version 4.3.5

- Improvement: Updated module documentation to use centralized documentation site.

### Version 4.3.4

- Improvement: Updated NuGet package versions.

### Version 4.3.3

- Improvement: Updated NuGet package versions.

### Version 4.3.2

- Improvement: Updated NuGet package versions.

### Version 4.3.1

- Improvement: Upgrades to interplay better with Blazor.Authentication module.
- 
### Version 4.3.0

- Improvement: Supporting async User access.

### Version 4.2.10

- Improvement: Updated NuGet package versions.

### Version 4.2.9

- Improvement: Updated NuGet package versions.

### Version 4.2.8

- Improvement: Replaced IdentityModel with Duende.IdentityModel
- Improvement: Added configuration options for different types of JWT authorization setup.
- Improvement: Updated NuGet package versions.

### Version 4.2.7

- Improvement: Updated NuGet package versions.

### Version 4.2.6

- Improvement: Updated NuGet package versions.

### Version 4.2.5

- Improvement: `ICurrentUserService` implementation updated to allow for it to be added as a singleton to the DI container 
- Improvement: Included module help topic.

### Version 4.2.4

- Improvement: Updated NuGet package versions.

### Version 4.2.3

- Improvement: Small updated to code comments and styling

### Version 4.2.2

- Improvement: Updated module NuGet packages infrastructure.
- Improvement: Internal updates to module project.

### Version 4.2.1

- Improvement: Updated NuGet packages to latest stables.
- Improvement: Added support for different UserId Types (guid, long, int).

### Version 4.2.0

- Improvement: Upgraded module to support new 4.1 SDK features.

### Version 4.1.7

- Improvement: Updated to be compatible with .NET 8.

### Version 4.1.6

- Improvement: Upgraded AppSettings integration to new paradigm.

### Version 4.1.4

- Improvement: Nuget package version of `Microsoft.AspNetCore.Authentication.JwtBearer` is now bumped to the latest version based on the configured .NET version to eliminate the known security vulnerabilities.

### Version 4.1.2

- Improvement: removed various compiler warnings.

### Version 4.1.1

- Improvement: dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 4.1.0

- Improvement: Incorporated changes based on changes made in `Intent.Application.Identity`.

### Version 4.0.1

- Improvement: `AspNetCoreIdentityConfigurationTemplate` now uses the `CSharpFileBuilder` templating method.

### Version 3.3.9

- Improvement: Null check added to HttpContext in the event that this gets used outside of an HttpContext scope.
