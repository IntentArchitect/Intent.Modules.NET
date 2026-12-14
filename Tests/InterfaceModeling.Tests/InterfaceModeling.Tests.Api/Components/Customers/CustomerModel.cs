using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Application.Customers;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Blazor.Templates.Client.ModelDefinitionTemplate", Version = "1.0")]

namespace InterfaceModeling.Tests.Api.Components.Customers
{
    public class CustomerModel : ICustomerContact
    {
        public string Name { get; set; }
        public string Email { get; set; }
        public Guid Id { get; set; }
    }
}