using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Types.Net.BlazorInterface", Version = "1.0")]

namespace InterfaceModeling.Tests.Api.Components.Customers
{
    public interface IPageInfo
    {
        string Title { get; }
    }
}