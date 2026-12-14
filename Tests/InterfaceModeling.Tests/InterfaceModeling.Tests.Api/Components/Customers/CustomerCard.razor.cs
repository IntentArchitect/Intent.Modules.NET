using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: IntentTemplate("Intent.Blazor.Templates.Client.RazorComponentCodeBehindTemplate", Version = "1.0")]

namespace InterfaceModeling.Tests.Api.Components.Customers
{
    public partial class CustomerCard : IPageInfo
    {
        public string Title { get; set; }
        public CustomerModel Customer { get; set; }
    }
}