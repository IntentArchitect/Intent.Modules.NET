using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Domain.Shared;

[assembly: IntentTemplate("Intent.Entities.DomainEntity", Version = "2.0")]

namespace InterfaceModeling.Tests.Domain.Customers
{
    public class Order : IAuditable
    {
        public Order()
        {
            CreatedBy = null!;
            Customer = null!;
        }

        public DateTime CreatedDate { get; set; }

        public string CreatedBy { get; set; }

        public Guid Id { get; set; }

        public decimal Total { get; set; }

        public Guid CustomerId { get; set; }

        public virtual Customer Customer { get; set; }
    }
}