using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Types.Net.ApplicationInterface", Version = "1.0")]

namespace InterfaceModeling.Tests.Application.Customers
{
    public interface ICustomerContact
    {
        string Email { get; }
        string Name { get; }
    }
}