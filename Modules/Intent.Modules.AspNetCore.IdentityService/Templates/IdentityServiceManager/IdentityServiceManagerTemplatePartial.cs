using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using Intent.Engine;
using Intent.Exceptions;
using Intent.Modelers.Services.Api;
using Intent.Modules.AspNetCore.Identity;
using Intent.Modules.AspNetCore.IdentityService.Settings;
using Intent.Modules.AspNetCore.IdentityService.Templates.IdentityEmailSenderInterface;
using Intent.Modules.AspNetCore.IdentityService.Templates.IdentityServiceManagerInterface;
using Intent.Modules.AspNetCore.IdentityService.Templates.TokenServiceInterface;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Configuration;
using Intent.Modules.Common.CSharp.DependencyInjection;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.Modules.Constants;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.AspNetCore.IdentityService.Templates.IdentityServiceManager
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class IdentityServiceManagerTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.AspNetCore.IdentityService.IdentityServiceManager";

        /// <summary>The appsetting holding the client's email confirmation page URL; empty links to the ConfirmEmail endpoint.</summary>
        public const string ConfirmEmailUrlSetting = "IdentityService:ConfirmEmailUrl";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public IdentityServiceManagerTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddUsing("Microsoft.AspNetCore.Identity")
                .AddUsing("Microsoft.AspNetCore.Authentication")
                .AddUsing("Microsoft.AspNetCore.WebUtilities")
                .AddUsing("Microsoft.Extensions.Options")
                .AddUsing("Microsoft.AspNetCore.Authentication.BearerToken")
                .AddUsing("Microsoft.Extensions.Configuration")
                .AddUsing("System.Text")
                .AddUsing("System.Diagnostics")
                .AddUsing("System.IdentityModel.Tokens.Jwt")
                .AddUsing("System.Security.Claims")
                .AddUsing("Microsoft.AspNetCore.Http")
                .AddUsing("Microsoft.AspNetCore.Routing")
                .AddClass($"IdentityServiceManager", @class =>
                {
                    GetTypeName(TokenServiceInterfaceTemplate.TemplateId);
                    var interfaceTypeName = GetTypeName("Intent.AspNetCore.IdentityService.IdentityServiceManagerInterface");
                    var signInFailedException = this.GetSignInFailedExceptionName();
                    var dtoModels = this.ExecutionContext.MetadataManager.GetDesigner(this.ExecutionContext.GetApplicationConfig().Id, Designers.Services).GetDTOModels();
                    var loginRequestDto = dtoModels.FirstOrDefault(x => x.Name == "LoginRequestDto");

                    if (loginRequestDto is null)
                    {
                        var package = this.ExecutionContext.MetadataManager.GetDesigner(this.ExecutionContext.GetApplicationConfig().Id, Designers.Services).Packages.FirstOrDefault();
                        if (package is null)
                        {
                            throw new Exception("No package found. Please create a package and uninstall and re-install the Intent.AspNetCore.IdentityService module.");
                        }
                        throw new ElementException(package, "No LoginRequestDto found. Please uninstall and re-install the Intent.AspNetCore.IdentityService module.");
                    }

                    var typeName = GetFullyQualifiedTypeName("Intent.Application.Dtos.DtoModel", loginRequestDto);
                    UseType(typeName);

                    // Identity errors become a 400 through the exception filter's FluentValidation case, which exists only
                    // when FluentValidation is installed; without it they stay unhandled exceptions, as before.
                    var useFluentValidation = ExecutionContext
                        .FindTemplateInstances<IClassProvider>(TemplateDependency.OnTemplate("Application.Validation"))
                        .Concat(ExecutionContext.FindTemplateInstances<IClassProvider>(TemplateDependency.OnTemplate("Application.Validation.Dto")))
                        .Any();
                    if (useFluentValidation)
                    {
                        CSharpFile.AddUsing("FluentValidation");
                        CSharpFile.AddUsing("FluentValidation.Results");
                    }

                    var accessTokenResponseDto = dtoModels.FirstOrDefault(x => x.Name == "AccessTokenResponseDto");
                    var returnsRefreshToken = accessTokenResponseDto?.Fields.Any(f => f.Name == "RefreshToken") ?? true;

                    EmitOrPublish(new AppSettingRegistrationRequest(ConfirmEmailUrlSetting, string.Empty));

                    @class.ImplementsInterface(interfaceTypeName);

                    @class.AddField("string", "confirmEmailEndpointName", c => c.PrivateConstant("\"ConfirmEmail\""));

                    @class.AddConstructor(ctor =>
                    {
                        ctor.AddParameter($"UserManager<{this.GetIdentityUserClass()}>", "userManager", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                        ctor.AddParameter($"SignInManager<{this.GetIdentityUserClass()}>", "signInManager", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                        ctor.AddParameter($"IUserStore<{this.GetIdentityUserClass()}>", "userStore", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                        ctor.AddParameter("TimeProvider", "timeProvider", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                        ctor.AddParameter("IOptionsMonitor<BearerTokenOptions>", "bearerTokenOptions", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                        ctor.AddParameter($"{GetTypeName(IdentityEmailSenderInterfaceTemplate.TemplateId)}", "emailSender", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                        ctor.AddParameter("LinkGenerator", "linkGenerator", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                        ctor.AddParameter("IHttpContextAccessor", "httpContextAccessor", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                        ctor.AddParameter("ITokenService", "tokenService", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                        ctor.AddParameter("IConfiguration", "configuration", param =>
                        {
                            param.IntroduceReadonlyField();
                        });
                    });

                    GetTypeName("Intent.Entities.NotFoundException");

                    @class.AddMethod("string", "ConfirmEmail", m =>
                    {
                        m.Async();

                        m.AddParameter("string", "userId");
                        m.AddParameter("string", "code");
                        m.AddParameter("string?", "changedEmail");

                        // A failed confirmation is a 401, as with ASP.NET Core Identity's MapIdentityApi.
                        m.AddIfStatement("await _userManager.FindByIdAsync(userId) is not { } user", c => c.AddStatement("throw new UnauthorizedAccessException();"));

                        m.AddTryBlock(t =>
                        {
                            t.AddStatement("code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));");
                        }).AddCatchBlock(c => c.AddStatement("throw new UnauthorizedAccessException();"));

                        m.AddStatement("IdentityResult result;");

                        m.AddIfStatement("string.IsNullOrEmpty(changedEmail)", c =>
                        {
                            c.AddStatement("result = await _userManager.ConfirmEmailAsync(user, code);");
                        })
                        .AddElseStatement(e =>
                        {
                            e.AddStatement("result = await _userManager.ChangeEmailAsync(user, changedEmail, code);");
                            e.AddIfStatement("result.Succeeded", eIf => eIf.AddStatement("result = await _userManager.SetUserNameAsync(user, changedEmail);"));
                        });

                        m.AddIfStatement("!result.Succeeded", c => c.AddStatement("throw new UnauthorizedAccessException();"));

                        m.AddReturn("\"Thank you for confirming your email.\"");
                    });

                    @class.AddMethod("Task", "ForgotPassword", m =>
                    {
                        m.Async();
                        m.AddParameter("ForgotPasswordRequestDto", "resetRequest");

                        m.AddStatement("var user = await _userManager.FindByEmailAsync(resetRequest.Email);");

                        m.AddIfStatement("user is not null && await _userManager.IsEmailConfirmedAsync(user)", i =>
                        {
                            i.AddStatement("var code = await _userManager.GeneratePasswordResetTokenAsync(user);");
                            i.AddStatement("code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));");
                            i.AddStatement("await _emailSender.SendPasswordResetCodeAsync(user, resetRequest.Email, code);");
                        });
                    });

                    @class.AddMethod("InfoResponseDto", "GetInfo", m =>
                    {
                        m.Async();

                        m.AddIfStatement("await GetCurrentUserAsync() is not { } user", c => c.AddStatement("throw new NotFoundException();"));

                        m.AddReturn("await CreateInfoResponse(user, _userManager);");
                    });

                    @class.AddMethod("AccessTokenResponseDto", "Login", m =>
                    {
                        m.Async();
                        m.AddParameter("LoginRequestDto", "login");
                        m.AddParameter("bool?", "useCookies");
                        m.AddParameter("bool?", "useSessionCookies");

                        // A failed sign-in throws SignInFailedException, a 401 whose detail is the SignInResult ("Failed",
                        // "LockedOut" or "NotAllowed"), as with ASP.NET Core Identity's MapIdentityApi. An unknown email gives the
                        // same "Failed" as a wrong password.
                        m.AddStatement("var user = await _userManager.FindByEmailAsync(login.Email);");

                        m.AddIfStatement("user is null", i =>
                        {
                            i.AddStatement($"throw new {signInFailedException}(SignInResult.Failed.ToString());");
                        });

                        m.AddStatement("var result = await _signInManager.CheckPasswordSignInAsync(user, login.Password, lockoutOnFailure: true);");

                        m.AddIfStatement("!result.Succeeded", i =>
                        {
                            i.AddStatement($"throw new {signInFailedException}(result.ToString());");
                        });

                        // Two-factor is checked here rather than with SignInManager's two-factor sign-in, which keeps the
                        // half-signed-in user in an Identity cookie: this service issues bearer tokens and registers no
                        // cookie schemes. CheckPasswordSignInAsync never reports RequiresTwoFactor, so the check is explicit.
                        m.AddIfStatement("await _userManager.GetTwoFactorEnabledAsync(user)", i =>
                        {
                            i.AddIfStatement("!string.IsNullOrEmpty(login.TwoFactorCode)", iIf =>
                            {
                                iIf.AddIfStatement("!await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, login.TwoFactorCode)", fail =>
                                {
                                    fail.AddStatement("await _userManager.AccessFailedAsync(user);");
                                    fail.AddStatement($"throw new {signInFailedException}((await _userManager.IsLockedOutAsync(user) ? SignInResult.LockedOut : SignInResult.Failed).ToString());");
                                });
                            }).AddElseIfStatement("!string.IsNullOrEmpty(login.TwoFactorRecoveryCode)", e =>
                            {
                                e.AddIfStatement("!(await _userManager.RedeemTwoFactorRecoveryCodeAsync(user, login.TwoFactorRecoveryCode)).Succeeded", fail =>
                                {
                                    fail.AddStatement("await _userManager.AccessFailedAsync(user);");
                                    fail.AddStatement($"throw new {signInFailedException}((await _userManager.IsLockedOutAsync(user) ? SignInResult.LockedOut : SignInResult.Failed).ToString());");
                                });
                            }).AddElseStatement(e =>
                            {
                                e.AddStatement("throw CreateValidationException(\"RequiresTwoFactor\", \"Two-factor authentication is enabled for this account. Provide a two-factor code or a recovery code.\");");
                            });

                            // CheckPasswordSignInAsync leaves the failed-attempt count alone for a user with 2FA on, so it is reset
                            // here once the second factor passes, as SignInManager's own two-factor sign-in does. Otherwise
                            // failures pile up across successful sign-ins and the user is eventually locked out.
                            i.AddStatement("await _userManager.ResetAccessFailedCountAsync(user);");
                        });

                        m.AddStatement("var token = _tokenService.GenerateAccessToken(user.UserName!, await GetAccessTokenClaimsAsync(user));");

                        // Nothing is written to the user on sign-in: the refresh token carries what Refresh checks.
                        if (returnsRefreshToken)
                        {
                            m.AddStatement("var refreshToken = _tokenService.GenerateRefreshToken(user.UserName!, await _userManager.GetSecurityStampAsync(user));");
                        }

                        m.AddObjectInitializerBlock("var response = new AccessTokenResponseDto", c =>
                        {
                            c.AddInitStatement("AccessToken", "token.Token");
                            c.AddInitStatement("ExpiresIn", "(long)(token.Expiry - DateTime.UtcNow).TotalSeconds");
                            if (returnsRefreshToken)
                            {
                                c.AddInitStatement("RefreshToken", "refreshToken.Token");
                            }
                            c.AddInitStatement("TokenType", "\"Bearer\"");
                            c.WithSemicolon();
                        });

                        m.AddReturn("response");
                    });

                    @class.AddMethod("AccessTokenResponseDto", "Refresh", m =>
                    {
                        m.Async();
                        m.AddParameter("RefreshRequestDto", "refreshRequest");

                        // A refused refresh is a 401, as with ASP.NET Core Identity's MapIdentityApi.
                        m.AddIfStatement("_tokenService.ReadRefreshToken(refreshRequest.RefreshToken) is not { } refreshToken", i =>
                        {
                            i.AddStatement("throw new UnauthorizedAccessException();");
                        });

                        m.AddStatement("var user = await _userManager.FindByNameAsync(refreshToken.Username);");

                        // A changed security stamp (a password change, for example) revokes the refresh token, and a user who
                        // may no longer sign in (locked out, or unconfirmed when confirmation is required) can't refresh either.
                        m.AddIfStatement("user is null || await _userManager.GetSecurityStampAsync(user) != refreshToken.SecurityStamp || !await _signInManager.CanSignInAsync(user)", i =>
                        {
                            i.AddStatement("throw new UnauthorizedAccessException();");
                        });

                        m.AddStatement("var token = _tokenService.GenerateAccessToken(user.UserName!, await GetAccessTokenClaimsAsync(user));");

                        if (returnsRefreshToken)
                        {
                            m.AddStatement("var newRefreshToken = _tokenService.GenerateRefreshToken(user.UserName!, refreshToken.SecurityStamp);");
                        }

                        m.AddObjectInitializerBlock("var response = new AccessTokenResponseDto", c =>
                        {
                            c.AddInitStatement("AccessToken", "token.Token");
                            c.AddInitStatement("ExpiresIn", "(long)(token.Expiry - DateTime.UtcNow).TotalSeconds");
                            if (returnsRefreshToken)
                            {
                                c.AddInitStatement("RefreshToken", "newRefreshToken.Token");
                            }
                            c.AddInitStatement("TokenType", "\"Bearer\"");
                            c.WithSemicolon();
                        });

                        m.AddReturn("response");
                    });

                    @class.AddMethod("Task", "Register", m =>
                    {
                        m.Async();
                        m.AddParameter("RegisterRequestDto", "registration");

                        m.AddIfStatement("!_userManager.SupportsUserEmail", i => i.AddStatement("throw new NotSupportedException($\"{nameof(IdentityServiceManager)} requires a user store with email support.\");"));

                        m.AddStatement($"var emailStore = (IUserEmailStore<{this.GetIdentityUserClass()}>)_userStore;");
                        m.AddStatement("var email = registration.Email;");

                        m.AddStatement($"var user = new {this.GetIdentityUserClass()} {{ Id = Guid.NewGuid().ToString() }};");
                        m.AddStatement("await _userStore.SetUserNameAsync(user, email, CancellationToken.None);");
                        m.AddStatement("await emailStore.SetEmailAsync(user, email, CancellationToken.None);");
                        m.AddStatement("var result = await _userManager.CreateAsync(user, registration.Password);");

                        m.AddIfStatement("!result.Succeeded", i => i.AddStatement("throw CreateValidationException(result);"));

                        if (ExecutionContext.Settings.GetIdentityServiceSettings().RequiresConfirmedAccount())
                        {
                            m.AddStatement("await SendConfirmationEmailAsync(user, _userManager, _httpContextAccessor.HttpContext!,email);");
                        }
                    });

                    @class.AddMethod("bool", "ResendConfirmationEmail", m =>
                    {
                        m.Async();
                        m.AddParameter("ResendConfirmationEmailRequestDto", "resendRequest");

                        m.AddIfStatement("await _userManager.FindByEmailAsync(resendRequest.Email) is not { } user", i => i.AddReturn("false"));

                        m.AddStatement("await SendConfirmationEmailAsync(user, _userManager, _httpContextAccessor.HttpContext!,resendRequest.Email);");
                        m.AddReturn("true");
                    });

                    @class.AddMethod("Task", "ResetPassword", m =>
                    {
                        m.Async();
                        m.AddParameter("ResetPasswordRequestDto", "resetRequest");

                        m.AddStatement("var user = await _userManager.FindByEmailAsync(resetRequest.Email);");

                        // As ASP.NET Core Identity's own /resetPassword: an unknown or unconfirmed user gets the same invalid-token
                        // error as a bad code, so the response doesn't reveal which accounts exist.
                        m.AddIfStatement("user is null || !(await _userManager.IsEmailConfirmedAsync(user))", i => i.AddStatement("throw CreateValidationException(IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken()));"));

                        m.AddStatement("IdentityResult result;");

                        m.AddTryBlock(t =>
                        {
                            t.AddStatement("var code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(resetRequest.ResetCode));");
                            t.AddStatement("result = await _userManager.ResetPasswordAsync(user, code, resetRequest.NewPassword);");
                        }).AddCatchBlock(c =>
                        {
                            c.WithExceptionType("FormatException");
                            c.AddStatement("result = IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken());");
                        });

                        m.AddIfStatement("!result.Succeeded", i => i.AddStatement("throw CreateValidationException(result);"));
                    });

                    @class.AddMethod("InfoResponseDto", "UpdateInfo", m =>
                    {
                        m.Async();
                        m.AddParameter("InfoRequestDto", "infoRequest");

                        m.AddIfStatement("await GetCurrentUserAsync() is not { } user", c => c.AddStatement("throw new NotFoundException();"));

                        m.AddIfStatement("!string.IsNullOrEmpty(infoRequest.NewPassword)", i =>
                        {
                            i.AddIfStatement("string.IsNullOrEmpty(infoRequest.OldPassword)", iIf => iIf.AddStatement("throw CreateValidationException(\"OldPasswordRequired\", \"The old password is required to set a new password. If the old password is forgotten, use ResetPassword.\");"));
                            i.AddStatement("var changePasswordResult = await _userManager.ChangePasswordAsync(user, infoRequest.OldPassword, infoRequest.NewPassword);");
                            i.AddIfStatement("!changePasswordResult.Succeeded", iIf => iIf.AddStatement("throw CreateValidationException(changePasswordResult);"));
                        });

                        m.AddIfStatement("!string.IsNullOrEmpty(infoRequest.NewEmail)", i =>
                        {
                            i.AddStatement("var email = await _userManager.GetEmailAsync(user);");

                            i.AddIfStatement("email != infoRequest.NewEmail", iIf => iIf.AddStatement("await SendConfirmationEmailAsync(user, _userManager, _httpContextAccessor.HttpContext!,infoRequest.NewEmail, isChange: true);"));
                        });

                        m.AddReturn("await CreateInfoResponse(user, _userManager);");
                    });

                    @class.AddMethod("TwoFactorResponseDto", "UpdateTwoFactor", m =>
                    {
                        m.Async();
                        m.AddParameter("TwoFactorRequestDto", "tfaRequest");

                        m.AddIfStatement("await GetCurrentUserAsync() is not { } user", c => c.AddStatement("throw new NotFoundException();"));

                        m.AddIfStatement("tfaRequest.Enable == true", i =>
                        {
                            i.AddIfStatement("tfaRequest.ResetSharedKey", iIf => iIf.AddStatement("throw CreateValidationException(\"CannotResetSharedKeyAndEnable\", \"Resetting the 2fa shared key must disable 2fa until a 2fa token based on the new shared key is validated.\");"))
                            .AddElseIfStatement("string.IsNullOrEmpty(tfaRequest.TwoFactorCode)", ieIf => ieIf.AddStatement("throw CreateValidationException(\"RequiresTwoFactor\", \"No 2fa token was provided by the request. A valid 2fa token is required to enable 2fa.\");"))
                            .AddElseIfStatement("!await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, tfaRequest.TwoFactorCode)", ieIf => ieIf.AddStatement("throw CreateValidationException(\"InvalidTwoFactorCode\", \"The 2fa token provided by the request was invalid. A valid 2fa token is required to enable 2fa.\");"));
                            i.AddStatement("await _userManager.SetTwoFactorEnabledAsync(user, true);");
                        })
                        .AddElseIfStatement("tfaRequest.Enable == false || tfaRequest.ResetSharedKey", e =>
                        {
                            e.AddStatement("await _userManager.SetTwoFactorEnabledAsync(user, false);");
                        });

                        m.AddIfStatement("tfaRequest.ResetSharedKey", i => i.AddStatement("await _userManager.ResetAuthenticatorKeyAsync(user);"));

                        m.AddStatement("string[]? recoveryCodes = null;");

                        m.AddIfStatement("tfaRequest.ResetRecoveryCodes || (tfaRequest.Enable == true && await _userManager.CountRecoveryCodesAsync(user) == 0)", i =>
                        {
                            i.AddStatement("var recoveryCodesEnumerable = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);");
                            i.AddStatement("recoveryCodes = recoveryCodesEnumerable?.ToArray();");
                        });

                        // ForgetMachine and IsMachineRemembered are ASP.NET Core Identity's "remember this browser" cookie;
                        // bearer tokens have no remembered machine, so ForgetMachine has nothing to forget.
                        m.AddStatement("var key = await _userManager.GetAuthenticatorKeyAsync(user);");

                        m.AddIfStatement("string.IsNullOrEmpty(key)", i =>
                        {
                            i.AddStatement("await _userManager.ResetAuthenticatorKeyAsync(user);");
                            i.AddStatement("key = await _userManager.GetAuthenticatorKeyAsync(user);");

                            i.AddIfStatement("string.IsNullOrEmpty(key)", iIf => iIf.AddStatement("throw new NotSupportedException(\"The user manager must produce an authenticator key after reset.\");"));
                        });

                        m.AddObjectInitializerBlock("var response = new TwoFactorResponseDto", c =>
                        {
                            c.AddInitStatement("SharedKey ", "key");
                            c.AddInitStatement("RecoveryCodes", "recoveryCodes?.ToList()");
                            c.AddInitStatement("RecoveryCodesLeft", "recoveryCodes?.Length ?? await _userManager.CountRecoveryCodesAsync(user)");
                            c.AddInitStatement("IsTwoFactorEnabled ", "await _userManager.GetTwoFactorEnabledAsync(user)");
                            c.AddInitStatement("IsMachineRemembered ", "false");
                            c.WithSemicolon();
                        });

                        m.AddReturn("response");
                    });

                    // The signed-in user, by the JWT's sub claim (the user's id). UserManager.GetUserAsync reads the
                    // NameIdentifier claim type, which these tokens don't carry, so it would never find the user.
                    @class.AddMethod($"{this.GetIdentityUserClass()}?", "GetCurrentUserAsync", c =>
                    {
                        c.Private()
                        .Async();

                        c.AddStatement("var userId = _httpContextAccessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;");
                        c.AddReturn("userId is null ? null : await _userManager.FindByIdAsync(userId)");
                    });

                    // The access token carries the user's claims, its id as sub, and one "role" claim per Identity role, the
                    // claim type Intent.Security.JWT validates roles from (RoleClaimType = "role").
                    @class.AddField("string", "RoleClaimType", f => f.PrivateConstant("\"role\""));
                    @class.AddMethod("IList<Claim>", "GetAccessTokenClaimsAsync", c =>
                    {
                        c.Private()
                        .Async();

                        c.AddParameter(this.GetIdentityUserClass(), "user");

                        c.AddStatement("var claims = await _userManager.GetClaimsAsync(user);");
                        c.AddIfStatement("!claims.Any(c => c.Type == JwtRegisteredClaimNames.Sub)", i =>
                        {
                            i.AddStatement("claims.Add(new Claim(JwtRegisteredClaimNames.Sub, user.Id));");
                        });
                        c.AddIfStatement("_userManager.SupportsUserRole", i =>
                        {
                            i.AddForEachStatement("role", "await _userManager.GetRolesAsync(user)", f =>
                            {
                                f.AddIfStatement("!claims.Any(c => c.Type == RoleClaimType && c.Value == role)", fi =>
                                {
                                    fi.AddStatement("claims.Add(new Claim(RoleClaimType, role));");
                                });
                            });
                        });
                        c.AddReturn("claims");
                    });

                    @class.AddMethod("InfoResponseDto", "CreateInfoResponse", c =>
                    {
                        c.Private()
                        .Static()
                        .Async();

                        c.AddGenericParameter("TUser", out var tUser)
                            .AddGenericTypeConstraint(tUser, c => c
                            .AddType("class"));
                        c.AddParameter("TUser", "user");
                        c.AddParameter("UserManager<TUser>", "userManager");

                        c.AddReturn("new ()" +
                            "{" +
                            "   Email = await userManager.GetEmailAsync(user) ?? throw new NotSupportedException(\"Users must have an email.\")," +
                            "   IsEmailConfirmed = await userManager.IsEmailConfirmedAsync(user)" +
                            "}");
                    });

                    // Each Identity error becomes a validation failure keyed by its code, the shape of ASP.NET Core Identity's
                    // own ValidationProblem responses.
                    @class.AddMethod("Exception", "CreateValidationException", c =>
                    {
                        c.Private()
                        .Static();

                        c.AddParameter("IdentityResult", "result");

                        c.AddStatement("Debug.Assert(!result.Succeeded);");
                        if (useFluentValidation)
                        {
                            c.AddReturn("new ValidationException(result.Errors.Select(error => new ValidationFailure(error.Code, error.Description)))");
                        }
                        else
                        {
                            c.AddReturn("new Exception(string.Join(\"; \", result.Errors.GroupBy(error => error.Code).Select(group => $\"{group.Key}={string.Join(\",\", group.Select(error => error.Description))}\")))");
                        }
                    });

                    @class.AddMethod("Exception", "CreateValidationException", c =>
                    {
                        c.Private()
                        .Static();

                        c.AddParameter("string", "errorCode");
                        c.AddParameter("string", "errorDescription");

                        c.AddReturn(useFluentValidation
                            ? "new ValidationException(new[] { new ValidationFailure(errorCode, errorDescription) })"
                            : "new Exception($\"{errorCode}={errorDescription}\")");
                    });

                    @class.AddMethod("Task", "SendConfirmationEmailAsync", c =>
                    {
                        c.Private()
                        .Async();

                        c.AddParameter($"{this.GetIdentityUserClass()}", "user");
                        c.AddParameter($"UserManager<{this.GetIdentityUserClass()}>", "userManager");
                        c.AddParameter("HttpContext ", "context");
                        c.AddParameter("string", "email");
                        c.AddParameter("bool", "isChange = false");

                        c.AddStatement("var code = isChange ? await userManager.GenerateChangeEmailTokenAsync(user, email) : await userManager.GenerateEmailConfirmationTokenAsync(user);");
                        c.AddStatement("code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));");

                        c.AddStatement("var userId = await userManager.GetUserIdAsync(user);");

                        c.AddObjectInitializerBlock("var query = new Dictionary<string, string?>", block =>
                        {
                            block.AddInitStatement("[\"userId\"]", "userId");
                            block.AddInitStatement("[\"code\"]", "code");
                            block.WithSemicolon();
                        });

                        c.AddIfStatement("isChange", i => i.AddStatement("query.Add(\"changedEmail\", email);"));

                        // The link opens the client's confirmation page when IdentityService:ConfirmEmailUrl is set (that page
                        // calls ConfirmEmail with the userId, code and changedEmail query values), else the ConfirmEmail endpoint.
                        // The email is plain text, so the link is not HTML-encoded.
                        c.AddStatement($"var clientConfirmEmailUrl = _configuration[\"{ConfirmEmailUrlSetting}\"];");
                        c.AddStatement("string confirmEmailUrl;");
                        c.AddIfStatement("!string.IsNullOrWhiteSpace(clientConfirmEmailUrl)", i =>
                        {
                            i.AddStatement("confirmEmailUrl = QueryHelpers.AddQueryString(clientConfirmEmailUrl, query);");
                        }).AddElseStatement(e =>
                        {
                            e.AddStatement("confirmEmailUrl = _linkGenerator.GetUriByName(context, confirmEmailEndpointName, new RouteValueDictionary(query)) ?? throw new NotSupportedException($\"Could not find endpoint named '{confirmEmailEndpointName}'.\");");
                        });
                        c.AddStatement("await _emailSender.SendConfirmationLinkAsync(user, email, confirmEmailUrl);");
                    });
                });
        }

        public override void BeforeTemplateExecution()
        {
            base.BeforeTemplateExecution();
            if (!CanRunTemplate()) return;
            ExecutionContext.EventDispatcher.Publish(ContainerRegistrationRequest.ToRegister(this).ForInterface(GetTemplate<IdentityServiceManagerInterfaceTemplate>(IdentityServiceManagerInterfaceTemplate.TemplateId)));
        }

        [IntentManaged(Mode.Fully)]
        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Fully)]
        protected override CSharpFileConfig DefineFileConfig()
        {
            return CSharpFile.GetConfig();
        }

        [IntentManaged(Mode.Fully)]
        public override string TransformText()
        {
            return CSharpFile.ToString();
        }
    }
}
