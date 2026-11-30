using Intent.RoslynWeaver.Attributes;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.ExampleApp.Client.Common;
using MudBlazor.ExampleApp.Client.Components.Services;
using MudBlazor.Services;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Blazor.Templates.Client.ProgramTemplate", Version = "1.0")]

namespace MudBlazor.ExampleApp.Client
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);
            await LoadAppSettings(builder);
            builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
            builder.Services.AddClientServices(builder.Configuration);

            builder.Services.AddAuthorizationCore();

            builder.Services.AddMudServices();

            builder.Services.AddScoped<AuthenticationStateProvider, AnonymousAuthenticationStateProvider>();

            builder.Services.AddSingleton<ThemeService>();

            var host = builder.Build();
            await host.RunAsync();
        }

        public static async Task LoadAppSettings(WebAssemblyHostBuilder builder)
        {
            var configProxy = new HttpClient() { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
            using var response = await configProxy.GetAsync("appsettings.json");
            using var stream = await response.Content.ReadAsStreamAsync();
            builder.Configuration.AddJsonStream(stream);
        }
    }
}