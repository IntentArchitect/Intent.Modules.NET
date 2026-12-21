using System.Security.Claims;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.AspNetCore.IdentityService.TokenServiceInterface", Version = "1.0")]

namespace CleanArchitecture.IdentityService.Api.Services
{
    public interface ITokenService
    {
        (string Token, DateTime Expiry) GenerateAccessToken(string username, IList<Claim> claims);
        (string Token, DateTime Expiry) GenerateRefreshToken(string username, string securityStamp);
        (string Username, string SecurityStamp)? ReadRefreshToken(string? token);
        string? GetUsernameFromRefreshToken(string? token);
    }
}