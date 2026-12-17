### Version 4.3.1

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)

### Version 4.3.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0); 2.3.11 → 2.3.14 (netstandard2.0)
- Improvement: Added .NET 11 NuGet package versions.

### Version 4.2.12

- Fixed: Software Factory no longer crashes with a "Could not find template from dependency" error when a consumer entity generalizes from an Identity base class (e.g. `IdentityUser<T>`) and the "Separate State from Behaviour" domain setting is enabled.

### Version 4.2.11

- Improvement: Updated NuGet package versions.

### Version 4.2.10

- Improvement: Updated NuGet package versions.

### Version 4.2.9

- Improvement: Updated NuGet package versions.
- Improvement: Bumped persistence version dependency.

### Version 4.2.8

- Improvement: Updated NuGet package versions.

### Version 4.2.7

- Improvement: Updated module documentation to use centralized documentation site.

### Version 4.2.6

- Improvement: Updated NuGet package versions.

### Version 4.2.5

- Improvement: Updated NuGet package versions.

### Version 4.2.4

- Improvement: Added the constructor to the modelled `IdentityUser`

### Version 4.2.3

- Improvement: Updated NuGet package versions.

### Version 4.2.2

- Improvement: Updated NuGet package versions.

### Version 4.2.1

Fixed: Mismatch between DBbContext interface and DbContext properties

### Version 4.2.0

- Improvement: Added the ability to visually see AspNetCore.Identity within the domain designer.

### Version 4.1.7

- Improvement: Updated NuGet package versions.

### Version 4.1.6

- Improvement: Added `Distribution` role target for container configuration.
- Improvement: Made the DB Context template resolution a little smarter.
- Improvement: Added stereotype descriptions in preperation for Intent Architect 4.5. 
- Improvement: Updated NuGet package versions.
- Improvement: Added more description error message when required module is not installed.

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

- Various improvements when using the `Identity User` stereotype:
  - When applying the `Identity User` stereotype to a `Class`, the designer will automatically update the class to ensure it has a primary key which matches the default primary key of ASP.NET Identity's User entity.
  - The software factory will output errors for common misconfigurations of the `Identity User` stereotype.
  - For the entity on which `Identity User` stereotype is applied, the `Id` property will no longer generated as it was hiding the same named property on the base type.
  - If the `Identity User` stereotype is applied to a class called "User" or "Users", there will no longer be a `Users` property generated on the `DbContext` as it was hiding the same named property on the base type.

### Version 4.0.6

- Updated `IdentityServer4.EntityFramework` nuget package to 7.0.9.

### Version 4.0.5

- Fixed: Under certain circumstances `Startup.cs` would not have `services.ConfigureIdentity();` added to it.
- Fixed: When applying `Identity` stereotype on a Class, it didn't update everywhere the appropriate Identity class.

### Version 4.0.4

- Updated dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 4.0.3

- Updated supported client version to [3.2.0, 5.0.0).

### Version 4.0.1

- Registration of ASP.NET Core Identity is now done without registration of Cookie based authentication.
