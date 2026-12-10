using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Domain.Services.Customers;
using InterfaceModeling.Tests.Domain.Shared;
using InterfaceModeling.Tests.Shared;

[assembly: IntentTemplate("Intent.Entities.DomainEntity", Version = "2.0")]

namespace InterfaceModeling.Tests.Domain.Customers
{
    public class Customer : IAuditable, INamed, IHasTenant, ICustomerContact
    {
        public Customer()
        {
            TenantId = null!;
            Name = null!;
            CreatedBy = null!;
            Email = null!;
        }

        public string TenantId { get; set; }

        public string Name { get; set; }

        public DateTime CreatedDate { get; set; }

        public string CreatedBy { get; set; }

        public Guid Id { get; set; }

        public string Email { get; set; }
    }
}