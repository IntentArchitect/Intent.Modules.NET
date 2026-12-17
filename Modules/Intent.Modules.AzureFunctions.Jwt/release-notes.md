### Version 1.1.1

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
- Fixed: .NET 10 and later projects now reference `Microsoft.Bcl.Cryptography` 10.0.16 (11.0.1 on .NET 11) directly, so the 10.0.2 that `JwtBearer` pulls in through `Microsoft.IdentityModel`, covered by [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), no longer resolves.

### Version 1.1.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0); 2.3.11 → 2.3.14 (netstandard2.0)
- Improvement: Added .NET 11 NuGet package versions.

### Version 1.0.4

- Improvement: Updated NuGet package versions.

### Version 1.0.3

- Improvement: Updated NuGet package versions.

### Version 1.0.2

- Improvement: Updated NuGet package versions.

### Version 1.0.1

- Improvement: Updated NuGet package versions.

### Version 1.0.0

- New Feature: Initial release of the Azure Functions JWT module.
