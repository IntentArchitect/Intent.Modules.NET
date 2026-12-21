using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.AspNetCore.IdentityService.SignInFailedException", Version = "1.0")]

namespace CleanArchitecture.IdentityService.Api.Services
{
    public class SignInFailedException : UnauthorizedAccessException
    {
        public SignInFailedException(string message) : base(message)
        {
        }
    }
}