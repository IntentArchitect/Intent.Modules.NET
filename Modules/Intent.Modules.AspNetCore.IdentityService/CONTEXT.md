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

- **Refresh tokens are stateless and carry the security stamp, from 2.0.0 (2.0.0-pre.2).** Until then Login and
  Refresh wrote the token to the user's `RefreshToken`/`RefreshTokenExpired` columns and Refresh compared it. One
  column means one session per user: a second sign-in (another device or tab) replaced the first session's token,
  which was then refused at its next refresh. Two writes at once also collided on Identity's `ConcurrencyStamp`:
  `UserManager.UpdateAsync` returned `ConcurrencyFailure` (ignored), the entity stayed modified, and the
  controller's unit-of-work `SaveChangesAsync` threw `DbUpdateConcurrencyException`, a 500. Found by the
  Intent.Angular.Authentication end-to-end tests (`Intent.Modules.Web/Tests/IdentityStore.*`). The token is now
  the data-protected `{ Username, Expiry, SecurityStamp }`; Refresh looks the user up by name and refuses it when
  the stamp differs or `SignInManager.CanSignInAsync` fails. That is how ASP.NET Core Identity's own `MapIdentityApi`
  bearer tokens work (`ValidateSecurityStampAsync` on refresh), so a password change revokes every token and
  `UpdateSecurityStampAsync` signs a user out everywhere. Rejected: keeping the column and retrying on concurrency
  failure (still one session per user); a refresh-token table (per-session revocation, but a new entity, migration
  and cleanup job for a need nobody has raised). The columns are left in consumers' Domain models: removing modelled
  properties is the consumer's call, and the `Migration_01_00_02_Pre_00` / `OnInstallMigration` that add them are
  unchanged so existing models stay valid. Tokens issued before 2.0.0-pre.2 lack the stamp and are refused, so users
  sign in once more.

- **Identity errors are a FluentValidation `ValidationException`, only when FluentValidation is installed.** The
  failures were `throw new Exception(...)`, a 500 with a stack trace. `Intent.AspNetCore.Controllers`' exception
  filter maps FluentValidation's `ValidationException` to a 400 `ValidationProblemDetails`, but only adds that case
  when an `Application.Validation` / `Application.Validation.Dto` template exists; the same check decides here, so
  the generated code never references a package the app lacks. One failure per `IdentityError`, keyed by its `Code`,
  matches `MapIdentityApi`'s `ValidationProblem`. Without FluentValidation the exception stays a plain `Exception`
  (a 500) with the codes in its message. Rejected: a module-owned exception type and filter case for these (the
  filter's 400 path already exists; contrast `SignInFailedException` below, which has no existing path to reuse). `ResetPassword` gives `InvalidToken` for an unknown or
  unconfirmed email as `MapIdentityApi` does, and now checks `ResetPasswordAsync`'s result, which it ignored.

- **Requires Confirmed Account also sets `IdentityOptions.SignIn.RequireConfirmedAccount`.** The setting only sent
  the confirmation email, so an unconfirmed user could still sign in. `ApplicationSecurityConfigurationExtension`
  appends a separate `services.Configure<IdentityOptions>(...)` to `Intent.AspNetCore.Identity`'s
  `ConfigureIdentity`: options configurations compose, and that template's own lambda belongs to another module.

- **The confirmation link is plain text and can open the client app (`IdentityService:ConfirmEmailUrl`).**
  `IdentityEmailSender` sends `IsBodyHtml = false`, so the old `HtmlEncoder.Encode` of the link (copied from
  `MapIdentityApi`, whose sample sender sends HTML) put `&amp;` in the URL. The reset code dropped the encoding for
  the same reason. When `IdentityService:ConfirmEmailUrl` is set, the link is that URL plus `userId`, `code` and
  `changedEmail`, the query Intent.Angular.Authentication's Confirm Email page reads; empty (the registered default)
  keeps the `ConfirmEmail` endpoint link. An appsetting rather than a module setting because the client URL differs
  per environment.

- **Two-factor authentication is checked by UserManager, not SignInManager, from 2.0.0 (2.0.0-pre.2).** The service
  registers Identity without its cookie schemes (`AddIdentityWithoutCookieAuth`) and issues bearer tokens, but the
  2FA code was copied from `MapIdentityApi`, which relies on them. So nothing worked: `CheckPasswordSignInAsync` never
  reports `RequiresTwoFactor` (only `PasswordSignInAsync` does), so a password alone signed in with 2FA on;
  `TwoFactorAuthenticatorSignInAsync` / `TwoFactorRecoveryCodeSignInAsync` need the `TwoFactorUserIdScheme` cookie;
  `IsTwoFactorClientRememberedAsync` / `ForgetTwoFactorClientAsync` need `TwoFactorRememberMeScheme` and would throw on
  every `UpdateTwoFactor`; and `UpdateTwoFactor` found the user with `UserManager.GetUserAsync`, which reads the
  NameIdentifier claim the JWT doesn't carry (always 404). Now `Login` checks `GetTwoFactorEnabledAsync` after the
  password and verifies the code with `VerifyTwoFactorTokenAsync` (authenticator provider) or
  `RedeemTwoFactorRecoveryCodeAsync`, calling `AccessFailedAsync` on a wrong one so lockout applies and
  `ResetAccessFailedCountAsync` on a right one (`CheckPasswordSignInAsync` skips the reset for 2FA users, so without it
  failures piled up across successful sign-ins until a spurious lockout); a missing code is
  a `400` `RequiresTwoFactor` validation problem (`MapIdentityApi` uses a 401 with that detail; the 400 is kept because
  the Angular client already reads it, and a client must tell "needs a code" from a failed sign-in). Every
  signed-in operation finds the user through `GetCurrentUserAsync` (the `sub` claim). "Remember this machine" is
  dropped: `ForgetMachine` is ignored and `IsMachineRemembered` is `false`. Rejected: registering Identity's cookie
  schemes just for 2FA (cookies in a bearer-token API, and the 2FA step would then need a second request carrying a
  cookie, which the Angular client doesn't send).

- **`InfoRequestDto` fields are nullable and `TwoFactorRequestDto`'s flags have no Not Empty, from 2.0.0
  (2.0.0-pre.2).** `OnInstallMigration` displayed the `InfoRequestDto` fields as `string?` but created them
  non-nullable, so the generated validator required all three; and it set Not Empty on the three `bool` flags, which
  FluentValidation fails for `false`, so 2FA could never be enabled. `OnInstallMigration` is fixed and
  `Migration_02_00_00_Pre_02` corrects existing consumers, changing a field only while it still has the shape the
  module created. With `OldPassword` nullable, `UpdateInfo` returns `OldPasswordRequired` for a new password without it,
  as `MapIdentityApi` does.

- **Access tokens carry Identity roles, as `role` claims, from 2.0.0 (2.0.0-pre.2).** `GetAccessTokenClaimsAsync`
  (shared by `Login` and `Refresh`) adds one `role` claim per `GetRolesAsync` role when the store supports roles,
  skipping one the user already has as a claim. `role` is the `RoleClaimType` Intent.Security.JWT configures, and the
  claim the Angular client reads. Before, only `GetClaimsAsync` was used, so roles assigned with `AddToRoleAsync` never
  reached the token and every role check failed (test apps worked around it by adding `role` as a user claim).
  `MapIdentityApi` includes roles through `IUserClaimsPrincipalFactory`; that factory's role claim type is
  `ClaimTypes.Role`, which `JwtSecurityTokenHandler` would write as the long URI, so the claims are built here instead.

- **Failures are aligned with `MapIdentityApi`, from 2.0.0 (2.0.0-pre.2).** A failed `Refresh` or `ConfirmEmail` throws
  `UnauthorizedAccessException` (an empty 401) instead of `ForbiddenAccessException` (403). A failed `Login` throws the
  module's own `SignInFailedException` (template `SignInFailedException`, beside `IdentityServiceManager`) whose message is
  the `SignInResult` string (`Failed`, `LockedOut`, `NotAllowed`); an unknown email or wrong 2FA code gives `Failed` too,
  so no answer reveals that an account exists or that its password was right. `ApplicationSecurityConfigurationExtension`
  adds a case for it to Intent.AspNetCore.Controllers' `ExceptionFilter` (found by its `exception-switch` metadata, as
  Intent.ModularMonolith.Host does) returning a 401 problem with the message as `detail`. The exception derives from
  `UnauthorizedAccessException`, so a host without that filter still answers 401; that is also why the case is moved
  above the filter's `UnauthorizedAccessException` case (CS8120 otherwise) after being appended at order 1000. Rejected:
  putting the message in the filter's `UnauthorizedAccessException` case itself (tried in 2.0.0-pre.2's development; it
  would send every such message to clients in every Controllers app, and .NET's own, from file and registry access, carry
  server paths). `ResendConfirmationEmail` already matches: its `bool` is internal, because the modelled operation returns
  nothing, so the endpoint answers an empty 200 for any email.

- **`Login`'s `useCookies` / `useSessionCookies` are modelled but ignored, and documented as such.** They mirror
  `MapIdentityApi`'s `/login`, where they pick the cookie or bearer scheme for `PasswordSignInAsync`. They never had
  an effect here: the old code set `SignInManager.AuthenticationScheme` but only called `CheckPasswordSignInAsync`,
  which signs no one in, and built its own JWT. They can't be honoured either, since no cookie scheme is registered
  (`AddIdentityWithoutCookieAuth`). 2.0.0-pre.2 dropped the dead scheme lines and the README says the parameters
  are ignored. Rejected: removing them from the modelled operation (a version migration and a contract break for no
  behaviour gain); rejecting `true` with a 400 (a runtime check on a parameter better removed, if anything).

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
  the only test app in this repo using this module: rebuild it with `-p:WarningsAsErrors=nullable` after changing a
  template. `Intent.Modules.Web/Tests/IdentityStore.Api` also uses it (Requires Confirmed Account on), with browser
  end-to-end tests in its `tools/e2e`.
