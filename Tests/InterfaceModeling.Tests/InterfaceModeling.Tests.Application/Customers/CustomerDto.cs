using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Dtos.DtoModel", Version = "1.0")]

namespace InterfaceModeling.Tests.Application.Customers
{
    public record CustomerDto : ICustomerContact
    {
        public CustomerDto()
        {
            Name = null!;
            Email = null!;
        }

        public string Name { get; init; }
        public string Email { get; init; }
        public Guid Id { get; init; }
    }
}