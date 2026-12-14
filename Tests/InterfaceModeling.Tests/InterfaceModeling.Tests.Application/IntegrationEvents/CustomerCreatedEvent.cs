using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Application.Customers;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Eventing.Contracts.IntegrationEventMessage", Version = "1.0")]

namespace InterfaceModeling.Tests.Eventing.Messages
{
    public record CustomerCreatedEvent : ICustomerContact
    {
        public CustomerCreatedEvent()
        {
            Name = null!;
            Email = null!;
            Summary = null!;
        }

        public string Name { get; init; }
        public string Email { get; init; }
        public Guid CustomerId { get; init; }
        public CustomerSummaryDto Summary { get; init; }
    }
}