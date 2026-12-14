using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Domain.Shared;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Eventing.Contracts.IntegrationEventDto", Version = "1.0")]

namespace InterfaceModeling.Tests.Eventing.Messages
{
    public class CustomerSummaryDto : INamed
    {
        public CustomerSummaryDto()
        {
        }

        public string Name { get; set; }
        public Guid Id { get; set; }

        public static CustomerSummaryDto Create(string name, Guid id)
        {
            return new CustomerSummaryDto
            {
                Name = name,
                Id = id
            };
        }
    }
}