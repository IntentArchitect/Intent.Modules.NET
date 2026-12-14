using System.Security.Claims;
using Intent.RoslynWeaver.Attributes;
using Microsoft.AspNetCore.Components.Authorization;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Blazor.Templates.Client.AnonymousAuthenticationStateProviderTemplate", Version = "1.0")]

namespace MudBlazor.ExampleApp.Client.Common
{
    public class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
    {
        private static readonly Task<AuthenticationState> AnonymousState = Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => AnonymousState;
    }
}