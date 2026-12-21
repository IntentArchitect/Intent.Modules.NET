# Intent.AspNetCore.IdentityService
This module adds ASP.NET Core Identity operations as a service to your application.

# What is ASP.NET Core Identity?
ASP.NET Core Identity is a membership system for ASP.NET Core applications.

It provides a comprehensive framework for managing users, passwords, roles, claims, tokens, and external logins in a secure and extensible way.

Learn more here: [documentation]('https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-9.0&tabs=visual-studio')

# Service Designer
Upon installation, Intent.AspNetCore.IdentityService will create a new service called IdentityService, exposing Http Operations for user registration, email confirmation, login, and other related actions.

The IdentityService comes fully configured to handle these operations through ASP.NET Core Identity.

If you wish to customize the behavior of a specific operation, simply remove the Identity Service Handler stereotype from that operation and implement your own logic.

![Service Designer](images/identity-service-handler.png)

# What's in This Module?

## IdentityService Interface & Implementation
Provides a default IdentityService interface and implementation with methods for:

Registering users

Confirming email addresses

Logging in

Resetting and changing passwords

## HTTP Endpoint Exposure
Each identity-related operation is automatically exposed as an HTTP endpoint, enabling straightforward integration with front-end or external client applications.

## Access Token Response
Successful login operations return an AccessTokenResponseDto, which includes:

A Bearer access token

A Refresh token

`ExpiresIn`: the access token's lifetime in seconds, as in OAuth 2.0's `expires_in`. Clients compute the expiry as the current time plus this value.

`Login` always answers with this token response. Its `useCookies` and `useSessionCookies` query parameters mirror ASP.NET Core Identity's `/login` endpoint but are ignored: the service issues bearer tokens only and registers no Identity cookie schemes, so it never sets a sign-in cookie.

The access token carries the user's claims, the user's id as `sub`, and one `role` claim for each of the user's ASP.NET Core Identity roles (assigned with `UserManager.AddToRoleAsync`). Intent.Security.JWT validates roles from the `role` claim, so `[Authorize(Roles = "Admin")]` and the Secured stereotype's roles work with them. A role reaches the token at the next sign-in or refresh.

## Refresh Tokens
The refresh token is self-contained, like ASP.NET Core Identity's own bearer tokens: it carries the user name, its expiry and the user's security stamp, protected with ASP.NET Core Data Protection. Nothing is stored on the user when signing in or refreshing, so:

- A user can be signed in on several devices or browser tabs at once, and each session refreshes on its own.
- `Refresh` refuses a token whose security stamp no longer matches the user's. Changing or resetting the password updates the stamp, so it revokes every refresh token issued before; call `UserManager.UpdateSecurityStampAsync` to sign a user out everywhere.
- `Refresh` also refuses a user who may no longer sign in, for example one who is locked out.

The `RefreshToken` and `RefreshTokenExpired` properties that earlier versions added to the identity user are no longer used. You can remove them from your Domain model.

## Errors
When FluentValidation is installed, a failed `Register`, `ResetPassword`, `UpdateInfo` (password change) or `UpdateTwoFactor` throws a FluentValidation `ValidationException` with one failure per ASP.NET Core Identity error, keyed by its code (e.g. `DuplicateUserName`, `PasswordTooShort`, `InvalidToken`). The exception filter turns it into a `400 Bad Request` validation problem, the same shape as ASP.NET Core Identity's own endpoints. `ResetPassword` gives the same `InvalidToken` error for an unknown or unconfirmed email as for a bad code, so it doesn't reveal which accounts exist.

A failed `Login`, `Refresh` or `ConfirmEmail` is a `401 Unauthorized`, as with ASP.NET Core Identity's endpoints. `Login` throws a generated `SignInFailedException` whose message is the sign-in result: `Failed` (an unknown email, a wrong password or a wrong two-factor code all give the same answer), `LockedOut`, or `NotAllowed` (for example, an unconfirmed email when confirmation is required). With Intent.AspNetCore.Controllers, the module adds a case to the generated `ExceptionFilter` that returns that result as the `401` problem's `detail`; other `UnauthorizedAccessException`s still get an empty `401`, so no other exception message reaches the client. `SignInFailedException` derives from `UnauthorizedAccessException`, so other hosts still answer `401`. `ResendConfirmationEmail` answers an empty `200` whether or not the email is registered.

## Email Confirmation
With the **Requires Confirmed Account** setting on, `Register` emails a confirmation link, and an unconfirmed user can't sign in or refresh: the module sets ASP.NET Core Identity's `SignIn.RequireConfirmedAccount` option.

The link opens the `ConfirmEmail` endpoint, which replies with a plain-text message. To send users to your client application's confirmation page instead, set `IdentityService:ConfirmEmailUrl` to that page's URL. The link is then that URL with `userId`, `code` and, for an email change, `changedEmail` query parameters, which the page passes to `ConfirmEmail`. The Intent.Angular.Authentication Confirm Email page reads exactly these:

```
"IdentityService": {
  "ConfirmEmailUrl": "https://app.yourdomain.com/account/confirm-email"
}
```

## Managing the Account
`GetInfo`, `UpdateInfo` and `UpdateTwoFactor` act on the signed-in user, identified by the access token's `sub` claim.

`UpdateInfo` takes any of its fields: `NewPassword` with `OldPassword` changes the password (a new password without the old one is a `400` `OldPasswordRequired` error), and `NewEmail` emails a confirmation link to the new address; the change applies once `ConfirmEmail` is called with that link's `changedEmail`.

## Two-Factor Authentication
Two-factor authentication uses an authenticator app (TOTP), with recovery codes as a fallback:

1. `UpdateTwoFactor` with an empty request returns the user's `SharedKey`, which the user adds to an authenticator app.
2. `UpdateTwoFactor` with `Enable = true` and a current `TwoFactorCode` from the app enables it and returns ten `RecoveryCodes`. Show them once; each works only once.
3. From then on `Login` needs the email, the password and either `TwoFactorCode` or `TwoFactorRecoveryCode`. Without one it returns a `400` `RequiresTwoFactor` validation problem, so a client can ask for the code and send the request again. A wrong code is a `401` `Failed` (or `LockedOut`) and counts as a failed sign-in towards lockout.
4. `UpdateTwoFactor` with `Enable = false` turns it off; `ResetSharedKey` and `ResetRecoveryCodes` issue new ones.

The service issues bearer tokens and uses no Identity cookies, so ASP.NET Core Identity's "remember this machine" doesn't apply: `ForgetMachine` does nothing and `IsMachineRemembered` is always `false`.

## Integrated with ASP.NET Core Identity
The module leverages UserManager, SignInManager, and RoleManager to perform operations securely using the built-in Identity framework.

## Customizable Handlers
To override the default implementation for an operation:

Remove the Identity Service Handler stereotype

Add your own custom logic while maintaining compatibility with the rest of the service

## Required Configuration

To enable JWT token generation, configure the following section to your application's configuration (e.g. appsettings.json):

```
"JwtToken": {
  "Issuer": "https://localhost:{sts_port}",
  "Audience": "api",
  "SigningKey": "Base64EncodedSuperStrongSigningKey",
  "AuthTokenExpiryTimeSpan": "02:00:00",
  "RefreshTokenExpiryTimeSpan": "3.00:00:00"
}
```

`Issuer`: The authority that issues the JWT.

`Audience`: The intended recipient of the JWT (e.g. your API).

`SigningKey`: A base64-encoded key used to sign and validate JWTs.

`AuthTokenExpiryTimeSpan`: Duration before the access token expires.

`RefreshTokenExpiryTimeSpan`: Duration before the refresh token expires.

This module also uses a default EmailSender implementation and the following needs to be configured:

```
"EmailSender": {
    "SmtpHost": "smtp.yourdomain.com",
    "SmtpPort": "587",
    "SenderEmail": "noreply@yourdomain.com",
    "SenderName": "YourAppName",
    "Username": "smtp-username",
    "Password": "smtp-password",
    "UseSsl": "true"
  }
```
