using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CleanArchitecture.IdentityService.Application.Identity;
using CleanArchitecture.IdentityService.Application.Interfaces;
using CleanArchitecture.IdentityService.Domain.Common.Exceptions;
using CleanArchitecture.IdentityService.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;
using Intent.RoslynWeaver.Attributes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.AspNetCore.IdentityService.IdentityServiceManager", Version = "1.0")]

namespace CleanArchitecture.IdentityService.Api.Services
{
    public class IdentityServiceManager : IIdentityServiceManager
    {
        private const string confirmEmailEndpointName = "ConfirmEmail";
        private const string RoleClaimType = "role";
        private readonly UserManager<ApplicationIdentityUser> _userManager;
        private readonly SignInManager<ApplicationIdentityUser> _signInManager;
        private readonly IUserStore<ApplicationIdentityUser> _userStore;
        private readonly TimeProvider _timeProvider;
        private readonly IOptionsMonitor<BearerTokenOptions> _bearerTokenOptions;
        private readonly IIdentityEmailSender _emailSender;
        private readonly LinkGenerator _linkGenerator;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _configuration;

        public IdentityServiceManager(UserManager<ApplicationIdentityUser> userManager,
            SignInManager<ApplicationIdentityUser> signInManager,
            IUserStore<ApplicationIdentityUser> userStore,
            TimeProvider timeProvider,
            IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
            IIdentityEmailSender emailSender,
            LinkGenerator linkGenerator,
            IHttpContextAccessor httpContextAccessor,
            ITokenService tokenService, IConfiguration configuration)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _userStore = userStore;
            _timeProvider = timeProvider;
            _bearerTokenOptions = bearerTokenOptions;
            _emailSender = emailSender;
            _linkGenerator = linkGenerator;
            _httpContextAccessor = httpContextAccessor;
            _tokenService = tokenService;
            _configuration = configuration;
        }

        public async Task<string> ConfirmEmail(string userId, string code, string? changedEmail)
        {
            if (await _userManager.FindByIdAsync(userId) is not { } user)
            {
                throw new UnauthorizedAccessException();
            }

            try
            {
                code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
            }
            catch
            {
                throw new UnauthorizedAccessException();
            }
            IdentityResult result;

            if (string.IsNullOrEmpty(changedEmail))
            {
                result = await _userManager.ConfirmEmailAsync(user, code);
            }
            else
            {
                result = await _userManager.ChangeEmailAsync(user, changedEmail, code);

                if (result.Succeeded)
                {
                    result = await _userManager.SetUserNameAsync(user, changedEmail);
                }
            }

            if (!result.Succeeded)
            {
                throw new UnauthorizedAccessException();
            }
            return "Thank you for confirming your email.";
        }

        public async Task ForgotPassword(ForgotPasswordRequestDto resetRequest)
        {
            var user = await _userManager.FindByEmailAsync(resetRequest.Email);

            if (user is not null && await _userManager.IsEmailConfirmedAsync(user))
            {
                var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                await _emailSender.SendPasswordResetCodeAsync(user, resetRequest.Email, code);
            }
        }

        public async Task<InfoResponseDto> GetInfo()
        {
            if (await GetCurrentUserAsync() is not { } user)
            {
                throw new NotFoundException();
            }
            return await CreateInfoResponse(user, _userManager); ;
        }

        public async Task<AccessTokenResponseDto> Login(LoginRequestDto login, bool? useCookies, bool? useSessionCookies)
        {
            var user = await _userManager.FindByEmailAsync(login.Email);

            if (user is null)
            {
                throw new SignInFailedException(SignInResult.Failed.ToString());
            }
            var result = await _signInManager.CheckPasswordSignInAsync(user, login.Password, lockoutOnFailure: true);

            if (!result.Succeeded)
            {
                throw new SignInFailedException(result.ToString());
            }

            if (await _userManager.GetTwoFactorEnabledAsync(user))
            {
                if (!string.IsNullOrEmpty(login.TwoFactorCode))
                {
                    if (!await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, login.TwoFactorCode))
                    {
                        await _userManager.AccessFailedAsync(user);
                        throw new SignInFailedException((await _userManager.IsLockedOutAsync(user) ? SignInResult.LockedOut : SignInResult.Failed).ToString());
                    }
                }
                else if (!string.IsNullOrEmpty(login.TwoFactorRecoveryCode))
                {
                    if (!(await _userManager.RedeemTwoFactorRecoveryCodeAsync(user, login.TwoFactorRecoveryCode)).Succeeded)
                    {
                        await _userManager.AccessFailedAsync(user);
                        throw new SignInFailedException((await _userManager.IsLockedOutAsync(user) ? SignInResult.LockedOut : SignInResult.Failed).ToString());
                    }
                }
                else
                {
                    throw CreateValidationException("RequiresTwoFactor", "Two-factor authentication is enabled for this account. Provide a two-factor code or a recovery code.");
                }
                await _userManager.ResetAccessFailedCountAsync(user);
            }
            var token = _tokenService.GenerateAccessToken(user.UserName!, await GetAccessTokenClaimsAsync(user));
            var refreshToken = _tokenService.GenerateRefreshToken(user.UserName!, await _userManager.GetSecurityStampAsync(user));

            var response = new AccessTokenResponseDto
            {
                AccessToken = token.Token,
                ExpiresIn = (long)(token.Expiry - DateTime.UtcNow).TotalSeconds,
                RefreshToken = refreshToken.Token,
                TokenType = "Bearer"
            };

            return response;
        }

        public async Task<AccessTokenResponseDto> Refresh(RefreshRequestDto refreshRequest)
        {
            if (_tokenService.ReadRefreshToken(refreshRequest.RefreshToken) is not { } refreshToken)
            {
                throw new UnauthorizedAccessException();
            }
            var user = await _userManager.FindByNameAsync(refreshToken.Username);

            if (user is null || await _userManager.GetSecurityStampAsync(user) != refreshToken.SecurityStamp || !await _signInManager.CanSignInAsync(user))
            {
                throw new UnauthorizedAccessException();
            }
            var token = _tokenService.GenerateAccessToken(user.UserName!, await GetAccessTokenClaimsAsync(user));
            var newRefreshToken = _tokenService.GenerateRefreshToken(user.UserName!, refreshToken.SecurityStamp);

            var response = new AccessTokenResponseDto
            {
                AccessToken = token.Token,
                ExpiresIn = (long)(token.Expiry - DateTime.UtcNow).TotalSeconds,
                RefreshToken = newRefreshToken.Token,
                TokenType = "Bearer"
            };

            return response;
        }

        public async Task Register(RegisterRequestDto registration)
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException($"{nameof(IdentityServiceManager)} requires a user store with email support.");
            }
            var emailStore = (IUserEmailStore<ApplicationIdentityUser>)_userStore;
            var email = registration.Email;
            var user = new ApplicationIdentityUser { Id = Guid.NewGuid().ToString() };
            await _userStore.SetUserNameAsync(user, email, CancellationToken.None);
            await emailStore.SetEmailAsync(user, email, CancellationToken.None);
            var result = await _userManager.CreateAsync(user, registration.Password);

            if (!result.Succeeded)
            {
                throw CreateValidationException(result);
            }
        }

        public async Task<bool> ResendConfirmationEmail(ResendConfirmationEmailRequestDto resendRequest)
        {
            if (await _userManager.FindByEmailAsync(resendRequest.Email) is not { } user)
            {
                return false;
            }
            await SendConfirmationEmailAsync(user, _userManager, _httpContextAccessor.HttpContext!, resendRequest.Email);
            return true;
        }

        public async Task ResetPassword(ResetPasswordRequestDto resetRequest)
        {
            var user = await _userManager.FindByEmailAsync(resetRequest.Email);

            if (user is null || !(await _userManager.IsEmailConfirmedAsync(user)))
            {
                throw CreateValidationException(IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken()));
            }
            IdentityResult result;

            try
            {
                var code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(resetRequest.ResetCode));
                result = await _userManager.ResetPasswordAsync(user, code, resetRequest.NewPassword);
            }
            catch (FormatException)
            {
                result = IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken());
            }

            if (!result.Succeeded)
            {
                throw CreateValidationException(result);
            }
        }

        public async Task<InfoResponseDto> UpdateInfo(InfoRequestDto infoRequest)
        {
            if (await GetCurrentUserAsync() is not { } user)
            {
                throw new NotFoundException();
            }

            if (!string.IsNullOrEmpty(infoRequest.NewPassword))
            {
                if (string.IsNullOrEmpty(infoRequest.OldPassword))
                {
                    throw CreateValidationException("OldPasswordRequired", "The old password is required to set a new password. If the old password is forgotten, use ResetPassword.");
                }
                var changePasswordResult = await _userManager.ChangePasswordAsync(user, infoRequest.OldPassword, infoRequest.NewPassword);

                if (!changePasswordResult.Succeeded)
                {
                    throw CreateValidationException(changePasswordResult);
                }
            }

            if (!string.IsNullOrEmpty(infoRequest.NewEmail))
            {
                var email = await _userManager.GetEmailAsync(user);

                if (email != infoRequest.NewEmail)
                {
                    await SendConfirmationEmailAsync(user, _userManager, _httpContextAccessor.HttpContext!, infoRequest.NewEmail, isChange: true);
                }
            }
            return await CreateInfoResponse(user, _userManager); ;
        }

        public async Task<TwoFactorResponseDto> UpdateTwoFactor(TwoFactorRequestDto tfaRequest)
        {
            if (await GetCurrentUserAsync() is not { } user)
            {
                throw new NotFoundException();
            }

            if (tfaRequest.Enable == true)
            {
                if (tfaRequest.ResetSharedKey)
                {
                    throw CreateValidationException("CannotResetSharedKeyAndEnable", "Resetting the 2fa shared key must disable 2fa until a 2fa token based on the new shared key is validated.");
                }
                else if (string.IsNullOrEmpty(tfaRequest.TwoFactorCode))
                {
                    throw CreateValidationException("RequiresTwoFactor", "No 2fa token was provided by the request. A valid 2fa token is required to enable 2fa.");
                }
                else if (!await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, tfaRequest.TwoFactorCode))
                {
                    throw CreateValidationException("InvalidTwoFactorCode", "The 2fa token provided by the request was invalid. A valid 2fa token is required to enable 2fa.");
                }
                await _userManager.SetTwoFactorEnabledAsync(user, true);
            }
            else if (tfaRequest.Enable == false || tfaRequest.ResetSharedKey)
            {
                await _userManager.SetTwoFactorEnabledAsync(user, false);
            }

            if (tfaRequest.ResetSharedKey)
            {
                await _userManager.ResetAuthenticatorKeyAsync(user);
            }
            string[]? recoveryCodes = null;

            if (tfaRequest.ResetRecoveryCodes || (tfaRequest.Enable == true && await _userManager.CountRecoveryCodesAsync(user) == 0))
            {
                var recoveryCodesEnumerable = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
                recoveryCodes = recoveryCodesEnumerable?.ToArray();
            }
            var key = await _userManager.GetAuthenticatorKeyAsync(user);

            if (string.IsNullOrEmpty(key))
            {
                await _userManager.ResetAuthenticatorKeyAsync(user);
                key = await _userManager.GetAuthenticatorKeyAsync(user);

                if (string.IsNullOrEmpty(key))
                {
                    throw new NotSupportedException("The user manager must produce an authenticator key after reset.");
                }
            }

            var response = new TwoFactorResponseDto
            {
                SharedKey = key,
                RecoveryCodes = recoveryCodes?.ToList(),
                RecoveryCodesLeft = recoveryCodes?.Length ?? await _userManager.CountRecoveryCodesAsync(user),
                IsTwoFactorEnabled = await _userManager.GetTwoFactorEnabledAsync(user),
                IsMachineRemembered = false
            };

            return response;
        }

        private async Task<ApplicationIdentityUser?> GetCurrentUserAsync()
        {
            var userId = _httpContextAccessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            return userId is null ? null : await _userManager.FindByIdAsync(userId);
        }

        private async Task<IList<Claim>> GetAccessTokenClaimsAsync(ApplicationIdentityUser user)
        {
            var claims = await _userManager.GetClaimsAsync(user);

            if (!claims.Any(c => c.Type == JwtRegisteredClaimNames.Sub))
            {
                claims.Add(new Claim(JwtRegisteredClaimNames.Sub, user.Id));
            }

            if (_userManager.SupportsUserRole)
            {
                foreach (var role in await _userManager.GetRolesAsync(user))
                {
                    if (!claims.Any(c => c.Type == RoleClaimType && c.Value == role))
                    {
                        claims.Add(new Claim(RoleClaimType, role));
                    }
                }
            }
            return claims;
        }

        private static async Task<InfoResponseDto> CreateInfoResponse<TUser>(TUser user, UserManager<TUser> userManager)
            where TUser : class
        {
            return new() { Email = await userManager.GetEmailAsync(user) ?? throw new NotSupportedException("Users must have an email."), IsEmailConfirmed = await userManager.IsEmailConfirmedAsync(user) };
        }

        private static Exception CreateValidationException(IdentityResult result)
        {
            Debug.Assert(!result.Succeeded);
            return new ValidationException(result.Errors.Select(error => new ValidationFailure(error.Code, error.Description)));
        }

        private static Exception CreateValidationException(string errorCode, string errorDescription)
        {
            return new ValidationException(new[] { new ValidationFailure(errorCode, errorDescription) });
        }

        private async Task SendConfirmationEmailAsync(
            ApplicationIdentityUser user,
            UserManager<ApplicationIdentityUser> userManager,
            HttpContext context,
            string email,
            bool isChange = false)
        {
            var code = isChange ? await userManager.GenerateChangeEmailTokenAsync(user, email) : await userManager.GenerateEmailConfirmationTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
            var userId = await userManager.GetUserIdAsync(user);

            var query = new Dictionary<string, string?>
            {
                ["userId"] = userId,
                ["code"] = code
            };

            if (isChange)
            {
                query.Add("changedEmail", email);
            }
            var clientConfirmEmailUrl = _configuration["IdentityService:ConfirmEmailUrl"];
            string confirmEmailUrl;

            if (!string.IsNullOrWhiteSpace(clientConfirmEmailUrl))
            {
                confirmEmailUrl = QueryHelpers.AddQueryString(clientConfirmEmailUrl, query);
            }
            else
            {
                confirmEmailUrl = _linkGenerator.GetUriByName(context, confirmEmailEndpointName, new RouteValueDictionary(query)) ?? throw new NotSupportedException($"Could not find endpoint named '{confirmEmailEndpointName}'.");
            }
            await _emailSender.SendConfirmationLinkAsync(user, email, confirmEmailUrl);
        }
    }
}