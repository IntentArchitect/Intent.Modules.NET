### Version 2.0.0

- Breaking: `AccessTokenResponseDto.ExpiresIn`, returned by `Login` and `Refresh`, is now the access token's lifetime in seconds (`long`). It was the absolute UTC expiry time (`DateTime`). This matches OAuth 2.0's `expires_in` and ASP.NET Core Identity's `/login` response, and is what the Intent Angular authentication client expects. A migration changes the field's type in your Services designer automatically. Update any client that reads `expiresIn` as a timestamp: compute the expiry as the current time plus `expiresIn` seconds, or read the JWT's `exp` claim.
- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.Identity` 2.3.14 → 2.3.15
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `System.IdentityModel.Tokens.Jwt` 8.23.0 → 8.25.0
- Fixed: Projects now reference `Microsoft.Bcl.Cryptography` 10.0.16 (11.0.1 on .NET 11) and `Microsoft.AspNetCore.WebUtilities` (10.0.16 on .NET 10, 2.3.15 on .NET Standard) directly, so neither the `Microsoft.Bcl.Cryptography` 10.0.2 that `System.IdentityModel.Tokens.Jwt` pulls in ([GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)) nor the `Microsoft.AspNetCore.WebUtilities` 2.3.x that `Microsoft.AspNetCore.Identity` pulls in ([GHSA-6527-9fp8-r4x6](https://github.com/advisories/GHSA-6527-9fp8-r4x6)) resolves any more.
- Fixed: Generated code now compiles without nullable warnings in projects with nullable reference types enabled, so it builds when warnings are treated as errors:
  - `EmailSenderOptions` no longer produces `CS8618`: its string properties are initialized to `string.Empty`.
  - `IdentityServiceManager` no longer produces `CS8602`, `CS8604` or `CS8519`.
- Fixed: Declared the missing dependency on `Intent.Application.ServiceImplementations` (4.7.9 or later, which brings a matching `Intent.Application.Contracts`). The module completes the generated identity service implementation, so without that module the Software Factory failed with a `NullReferenceException`.
- Fixed: `IdentityServiceManager.UpdateTwoFactor` threw `ArgumentNullException` when recovery codes were not regenerated. `RecoveryCodes` is now `null` in that case.
- Breaking: Refresh tokens are no longer stored on the user. They carry the user's security stamp instead, like ASP.NET Core Identity's own, so a user can be signed in on several devices at once, simultaneous sign-ins no longer fail with a `500` (`DbUpdateConcurrencyException`), and a password change revokes them. `ITokenService.GenerateRefreshToken` takes the security stamp, and refresh tokens issued by earlier versions are refused, so users sign in again once.
- Fixed: With FluentValidation installed, a failed `Register`, `ResetPassword`, password change or 2FA update returns a `400` validation problem keyed by the Identity error code instead of a `500`, and `ResetPassword` now rejects an invalid code instead of reporting success.
- Fixed: With Requires Confirmed Account on, an unconfirmed user can no longer sign in or refresh.
- Fixed: Two-factor authentication works with bearer tokens. `UpdateTwoFactor` no longer returns `404` for every user, its request no longer rejects `false` flags, and `Login` now requires the 2FA code (or a recovery code) once 2FA is enabled, answering `400` `RequiresTwoFactor` without one. "Remember this machine" is a cookie feature, so `ForgetMachine` does nothing and `IsMachineRemembered` is always `false`.
- Fixed: `UpdateInfo` no longer requires `NewEmail`, `NewPassword` and `OldPassword` all at once, so a password-only or email-only change works; a new password without the old one returns `400` `OldPasswordRequired`. A migration corrects `InfoRequestDto` and `TwoFactorRequestDto` in your Services designer.
- Fixed: Access tokens now carry the user's ASP.NET Core Identity roles, one `role` claim each (the claim type Intent.Security.JWT validates roles from), so `[Authorize(Roles = ...)]` and role checks work for roles assigned with `UserManager.AddToRoleAsync`. Before, only the user's claims were included.
- Breaking: Failed sign-ins, refreshes and email confirmations return `401` instead of `403`, as ASP.NET Core Identity's own endpoints do. A failed `Login` throws the new `SignInFailedException`, and with Intent.AspNetCore.Controllers its `ExceptionFilter` gains a case returning the reason as the problem's `detail`: `Failed` (unknown email, wrong password or wrong two-factor code), `LockedOut` or `NotAllowed` (for example, an unconfirmed email when confirmation is required).
- Fixed: The confirmation email's link no longer has `&amp;` in place of `&`. New `IdentityService:ConfirmEmailUrl` appsetting points the link at your client application's confirmation page instead of the `ConfirmEmail` endpoint.

### Version 1.1.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.Identity` 2.3.11 → 2.3.14
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0); 2.3.11 → 2.3.14 (netstandard2.0)
  - `System.IdentityModel.Tokens.Jwt` 8.19.1 → 8.23.0
- Improvement: Added .NET 11 NuGet package versions.

### Version 1.0.16

- Improvement: Upgraded to properly leverage the newer `EmitOrPublish` API so as to be able support advanced Codebase Structure scenarios.

### Version 1.0.15

- Improvement: Updated NuGet package versions.

### Version 1.0.14

- Fixed: Migration updated to correctly create the`extends` relationship between `ApplicationIdentityUser` and `IdentityUser<T>`.

### Version 1.0.13

- Fixed: `ApplicationIdentityUser` to have `Table` stereotype to ensure `IdentityUser<T>` table doesn't get created.

### Version 1.0.12

- Improvement: Updated NuGet package versions.

### Version 1.0.11

- Improvement: Updated NuGet package versions.
- Improvement: Bumped persistence dependency version.
- 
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
- Fixed: Had assumption ASP.NET Core Controllers module was installed.

### Version 1.0.3

- Fixed: Refresh Token information no longer added if not available on the identity user.

### Version 1.0.2

- Improvement: Updated to the lastes Intent.AspNetCore.Identity. ApplicationIdentityUser now inherits from the base type and can be modified within the domain designer.

### Version 1.0.1

- Improvement: Updated NuGet package versions.

### Version 1.0.0

Fixed: Updated module to also work with Modular Monolith Architectures

Fixed: If uninstalled and re-installed will no longer create duplicates and will only install in first service package.

Initial Release
