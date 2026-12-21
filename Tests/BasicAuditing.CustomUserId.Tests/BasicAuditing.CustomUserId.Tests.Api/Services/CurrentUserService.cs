using System;
using System.Security.Claims;
using System.Threading.Tasks;
using BasicAuditing.CustomUserId.Tests.Application.Common.Interfaces;
using Duende.IdentityModel;
using Intent.RoslynWeaver.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Identity.CurrentUserService", Version = "1.0")]

namespace BasicAuditing.CustomUserId.Tests.Api.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public Guid? UserId => GetUserId(GetClaimsPrincipal());
        public string? UserName => GetUserName(GetClaimsPrincipal());

        public Task<ICurrentUser?> GetAsync()
        {
            var claimsPrincipal = GetClaimsPrincipal();

            if (claimsPrincipal?.Identity?.IsAuthenticated != true)
            {
                return Task.FromResult((ICurrentUser?)null);
            }

            ICurrentUser currentUser = new CurrentUser(
                GetUserId(claimsPrincipal),
                GetUserName(claimsPrincipal),
                claimsPrincipal);

            return Task.FromResult<ICurrentUser?>(currentUser);
        }

        public async Task<bool> AuthorizeAsync(string policy)
        {
            if (GetClaimsPrincipal() == null)
            {
                return false;
            }

            var authService = GetAuthorizationService();

            if (authService == null)
            {
                return false;
            }

            var claimsPrinciple = GetClaimsPrincipal();
            return (await authService.AuthorizeAsync(claimsPrinciple!, policy))?.Succeeded ?? false;
        }

        public async Task<bool> IsInRoleAsync(string role)
        {
            return await Task.FromResult(GetClaimsPrincipal()?.IsInRole(role) ?? false);
        }

        private ClaimsPrincipal? GetClaimsPrincipal() => _httpContextAccessor?.HttpContext?.User;

        private IAuthorizationService? GetAuthorizationService() => _httpContextAccessor?.HttpContext?.RequestServices.GetService(typeof(IAuthorizationService)) as IAuthorizationService;

        private static string? GetUserName(ClaimsPrincipal? claimsPrincipal) => claimsPrincipal?.FindFirst(JwtClaimTypes.Name)?.Value;

        private static Guid? GetUserId(ClaimsPrincipal? claimsPrincipal) => Guid.TryParse(claimsPrincipal?.FindFirst(JwtClaimTypes.Subject)?.Value, out var parsed) ? parsed : default;
    }

    public record CurrentUser(Guid? Id, string? Name, ClaimsPrincipal Principal) : ICurrentUser;
}