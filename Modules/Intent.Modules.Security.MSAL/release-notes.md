### Version 4.4.2

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.AspNetCore.Authentication.OpenIdConnect` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.Identity.Web` 4.18.0 → 4.19.0
  - `Microsoft.Identity.Web.MicrosoftGraph` 4.18.0 → 4.19.0
  - `Microsoft.Identity.Web.UI` 4.18.0 → 4.19.0
- Fixed: Projects now reference `Microsoft.Bcl.Cryptography` 10.0.16 (11.0.1 on .NET 11) directly, so the 10.0.2 that `Microsoft.Identity.Web` and `JwtBearer` pull in through `Microsoft.IdentityModel`, covered by [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), no longer resolves.
- Fixed: `CurrentUserService.GetAsync()` now returns `null` for an anonymous request. It returned a user with a `null` `Id`, because an anonymous request still has an (unauthenticated) `HttpContext.User`, so the `[Authorize]` check on commands, queries and messages (MediatR, Mediator and Wolverine) let anonymous callers through when no roles or policies were listed.

### Version 4.4.1

- Improvement: Removed the registration for the deprecated `IdentityModel` NuGet package, superseded by `Duende.IdentityModel`; projects that still reference `IdentityModel` continue to have it removed.

### Version 4.4.0

- Improvement: Added .NET 11 NuGet package versions.
- Improvement: Updated NuGet package versions:
  - `Duende.IdentityModel` 7.0.0 → 7.1.0
  - `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0); 2.3.11 → 2.3.14 (netstandard2.0)
  - `Microsoft.AspNetCore.Authentication.OpenIdConnect` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0); 2.3.11 → 2.3.14 (netstandard2.0)
  - `Microsoft.Identity.Web` 4.12.2 → 4.18.0
  - `Microsoft.Identity.Web.MicrosoftGraph` 4.12.2 → 4.18.0
  - `Microsoft.Identity.Web.UI` 4.12.2 → 4.18.0 (net9.0, net8.0); 3.15.1 → 3.16.0 (net7.0, net6.0)

> ⚠️ **BREAKING CHANGES**
>
> This module update may change behaviour or cause compilation breaks in custom code you have written that relies on Microsoft.Identity.Web 4.15 and later, where authorization now fails when a configured scope or app-permission key is missing. For details see the [Microsoft.Identity.Web changelog](https://github.com/AzureAD/microsoft-identity-web/blob/master/changelog.md).

### Version 4.3.12

- Fixed: Software Factory crashed wiring up application security configuration and the current user service when generated into an application with more than one ASP.NET Core host. Both are now wired up for each host correctly.

### Version 4.3.11

- Improvement: Upgraded to properly leverage the newer `EmitOrPublish` API so as to be able support advanced Codebase Structure scenarios.

### Version 4.3.10

- Improvement: Updated NuGet package versions.

### Version 4.3.9

- Fixed: Minimum client version.

### Version 4.3.8

- Improvement: Updated NuGet package versions.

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

### Version 4.3.0

- Improvement: Supporting async User access.

### Version 4.2.13

- Improvement: Updated NuGet package versions.

### Version 4.2.12

- Improvement: Updated NuGet package versions.

### Version 4.2.11

- Improvement: Updated NuGet package versions.

### Version 4.2.10

- Improvement: Updated NuGet package versions.

### Version 4.2.9

- Improvement: Updated NuGet package versions.

### Version 4.2.8

- Improvement: Replaced IdentityModel with Duende.IdentityModel
- Improvement: Updated NuGet package versions.
- Fixed: Explicitly set `RoleClaimType` when calling `AddMicrosoftIdentityWebApi`

### Version 4.2.7

- Improvement: Updated NuGet package versions.

### Version 4.2.6

- Improvement: Updated NuGet package versions.

### Version 4.2.5

- Improvement: Updated NuGet package versions.

### Version 4.2.4

- Improvement: `ICurrentUserService` implementation updated to allow for it to be added as a singleton to the DI container
- Improvement: Included module help topic.

### Version 4.2.3

- Improvement: Updated NuGet package versions.

### Version 4.2.2

- Improvement: Updated module NuGet packages infrastructure.
- Improvement: Internal updates to module project.
- Fixed: Changed `JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();` to `JwtSecurityTokenHandler.DefaultMapInboundClaims = false;` to turn off JWT claim keys from being mapped to XML SOAP scheme URLs.

### Version 4.2.1

- Improvement: Updated NuGet packages to latest stables.
- Improvement: Added support for different UserId Types (guid, long, int).

### Version 4.2.0

- Improvement: Upgraded module to support new 4.1 SDK features.
 
### Version 4.1.7

- Improvement: Updated to be compatible with .NET 8.

### Version 4.1.6

- Improvement: Added `SignUpSignInPolicyId` configuration option for specifying the PolicyId / User Flow for B2C.

### Version 4.1.4

- Improvement: Nuget package version of `Microsoft.AspNetCore.Authentication.JwtBearer` is now bumped to the latest version based on the configured .NET version to eliminate the known security vulnerabilities.

### Version 4.1.3

- Improvement: Internal dependency version update to keep compatibility with other modules.

### Version 4.1.2

- Improvement: dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 4.1.1

- Improvement: supported client version to [3.4.0-pre.0, 5.0.0).

### Version 4.1.0

- Improvement: Incorporated changes based on changes made in `Intent.Application.Identity`.

### Version 3.3.1

- Improvement: Null check added to HttpContext in the event that this gets used outside of an HttpContext scope.

### Version 3.3.0

- New: Authentication library for Microsoft's Azure Active Directory.
