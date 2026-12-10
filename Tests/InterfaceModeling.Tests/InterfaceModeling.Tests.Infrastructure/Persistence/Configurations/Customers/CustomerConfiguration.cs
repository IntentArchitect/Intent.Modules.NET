using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.EntityFrameworkCore.EntityTypeConfiguration", Version = "1.0")]

namespace InterfaceModeling.Tests.Infrastructure.Persistence.Configurations.Customers
{
    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.TenantId)
                    .IsRequired();

            builder.Property(x => x.Name)
                    .IsRequired();

            builder.Property(x => x.CreatedDate)
                    .IsRequired();

            builder.Property(x => x.CreatedBy)
                    .IsRequired();

            builder.Property(x => x.Email)
                    .IsRequired();
        }
    }
}