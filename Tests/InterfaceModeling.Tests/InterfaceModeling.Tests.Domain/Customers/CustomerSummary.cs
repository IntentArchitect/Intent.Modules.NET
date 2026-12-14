using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Domain.Shared;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Entities.DataContract", Version = "1.0")]

namespace InterfaceModeling.Tests.Domain.Customers
{
    public record CustomerSummary : INamed, ITagged, IAuditable
    {
        public CustomerSummary(DateTime createdDate, string createdBy, IEnumerable<string> tags, string name)
        {
            CreatedDate = createdDate;
            CreatedBy = createdBy;
            Tags = tags;
            Name = name;
        }

        /// <summary>
        /// Required by Entity Framework.
        /// </summary>
        [IntentManaged(Mode.Fully)]
        protected CustomerSummary()
        {
            CreatedBy = null!;
            Tags = null!;
            Name = null!;
        }

        public DateTime CreatedDate { get; init; }
        public string CreatedBy { get; init; }
        public IEnumerable<string> Tags { get; init; }

        public string Name { get; init; }
    }
}