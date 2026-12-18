# Context: Intent.AspNetCore.IdentityService

## Purpose

Generates an ASP.NET Core Identity-based identity service (account endpoints, identity service manager, token
handling) and an SMTP email sender bound to an `EmailSender` appsettings section through `EmailSenderOptions`.

## Architectural Decisions

- **`EmailSenderOptions` string properties are initialized to `string.Empty`, unconditionally.** The class is
  populated by the configuration binder (`services.Configure<EmailSenderOptions>(configuration...)`), so the values
  are never set in a constructor, and in a nullable-enabled project the compiler reports `CS8618`, which breaks the
  build when warnings are treated as errors. `string.Empty` is valid in every C# version, so no nullable or
  language-version check is needed, and it matches Microsoft's options-pattern documentation. A missing setting
  fails much as `null` would: `SmtpClient` throws "SMTP host was not specified" and `MailAddress` rejects `""`.
  The int and bool properties are value types and need nothing. Rejected alternatives:
  - `= null!` (gated on `IsNullableAwareContext()`): only silences the compiler, needs the C# 8 check for the `!`,
    and is no safer at runtime than `string.Empty`.
  - `required` members: needs C# 11, so a language-version check, and says "the caller must set this", which
    doesn't hold for a type the binder fills. (It would compile: `Configure<T>` only constrains `T : class`.)
  - `string?` properties: these would push null checks into `IdentityEmailSender`, which uses the values directly
    to build `SmtpClient`, `NetworkCredential` and `MailAddress`.
  - `[Required]` + `AddOptions<T>().Bind(...).ValidateDataAnnotations().ValidateOnStart()`: the only option that
    is actually safer (fails at startup on missing config), but it changes the registration and introduces a
    pattern no other module in this repo uses yet. Worth its own work item, not part of a warning fix.

- **`AccessTokenResponseDto.ExpiresIn` is the token lifetime in seconds (`long`), from 2.0.0.** It began as
  `long` (2025-06-02), was switched to `DateTime` on 2025-06-06 (commit 44e2f31e8e1), with no recorded reason,
  apparently to match the new `TokenService`'s `(string Token, DateTime Expiry)`, and switched back in 2.0.0.
  Seconds is what OAuth 2.0 (`expires_in`), ASP.NET Core Identity's `AccessTokenResponse` and the older
  `Intent.AspNetCore.Identity.AccountController` module return. Clients rely on it too:
  `Intent.Angular.Authentication`'s `AuthService`/`JwtTokenStore` hard-code `expiresIn: number` and compute
  `Date.now() + expiresIn * 1000`. With a timestamp that gives `NaN`, and the client treats every token as expired.
  The template emits `(long)(token.Expiry - DateTime.UtcNow).TotalSeconds`. The DTO lives in the consumer's
  Services model, created once by `OnInstallMigration`, so the 2.0.0-pre.0 Version Migration converts an existing
  `ExpiresIn` from `DateTime` to `long`. It only touches the field while it is still `DateTime`, so a consumer's
  own choice is left alone. Rejected: keeping `DateTime` (breaks the standard and the Angular client); a separate
  `ExpiresAt` field (add it only if a client needs the absolute time, which the JWT's `exp` claim already gives).

## Module Interactions

- **Intent.Application.ServiceImplementations** — hard dependency, declared by hand in the `.imodspec` (floor
  4.7.9, which carries the `Intent.Application.Contracts` 5.1.7 floor this module's service interface needs;
  4.7.8 still declared Contracts 5.1.3). `IdentityServiceExtension` finds the `Intent.Application.ServiceImplementations.ServiceImplementation`
  template by id string and fills in the identity service's method bodies, so no code reference reveals it and
  the Software Factory never added it. It was missing until 2.0.0, which broke CQRS-only consumers (e.g. a
  Wolverine app) with a `NullReferenceException`. `Intent.Application.Contracts` comes transitively through it, and is deliberately not declared here: this
  module references no Contracts template or stereotype, so the Contracts floor belongs on ServiceImplementations.
  Exposing the service as endpoints also needs a service-contract dispatch module (e.g.
  `Intent.AspNetCore.Controllers.Dispatch.ServiceContract`). That one is the consumer's choice, so it isn't
  declared; the controller lookup in `ModifyIdentityServiceController` is null-guarded for that reason.

## Invariants & Constraints

- **Two direct references exist only as security pins: `Microsoft.Bcl.Cryptography` and `Microsoft.AspNetCore.WebUtilities`** (added to the
  Infrastructure DI project in `ApplicationSecurityConfigurationExtension`). Neither is used by generated code. They override
  vulnerable transitive versions that the referenced packages still request, even at their newest versions (checked 2026-12-18):
  `System.IdentityModel.Tokens.Jwt` 8.25.0 → `Microsoft.IdentityModel.Tokens` → `Microsoft.Bcl.Cryptography` >= 10.0.2
  (GHSA-jhxf-6qff-p2jg), and `Microsoft.AspNetCore.Identity` 2.3.15 → `Authentication.Cookies` → `Authentication` →
  `Http` >= 2.3.13 → `WebUtilities` >= 2.3.13 (GHSA-6527-9fp8-r4x6). Without them a consumer that treats NuGetAudit warnings
  as errors fails to restore. Remove a pin only once the upstream chain requests a patched version on its own. The
  `WebUtilities` rows deliberately match `Intent.Integration.HttpClients`, `Intent.Blazor.HttpClients` and
  `Intent.Dapr.AspNetCore.ServiceInvocation`, so the version is the same when these modules share a solution; keep them aligned.
  Rejected: a single 2.3.15 row for every framework, which matches the Identity 2.3.x line but would differ from those modules
  on .NET 8+.

- **Generated output must compile warning-free in a nullable-enabled project** (consumers build with warnings as
  errors). `IdentityServiceManager` and `TokenService` already emit `?` annotations unconditionally, so the module
  assumes C# 8+. That is why `IdentityServiceManager` uses `!` unconditionally, on `HttpContext` (always present
  in a request) and `user.UserName` (set to the email on register). `Tests/CleanArchitecture.IdentityService` is
  the only test app using this module: rebuild it with `-p:WarningsAsErrors=nullable` after changing a template.
