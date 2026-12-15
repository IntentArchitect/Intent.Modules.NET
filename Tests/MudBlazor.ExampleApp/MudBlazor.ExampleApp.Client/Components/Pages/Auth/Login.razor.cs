using Intent.RoslynWeaver.Attributes;
using MudBlazor.ExampleApp.Client.Pages.Auth;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: IntentTemplate("Intent.Blazor.Templates.Client.PageCodeBehindTemplate", Version = "1.0")]

namespace MudBlazor.ExampleApp.Client.Components.Pages.Auth
{
    public partial class Login
    {
        public string ErrorMessage { get; set; }
        public LoginModel Model { get; set; } = new();

        protected override async Task OnInitializedAsync()
        {
        }

        private async Task OnLoginClicked()
        {
        }

        private void OnRegisterClicked()
        {
        }
    }
}