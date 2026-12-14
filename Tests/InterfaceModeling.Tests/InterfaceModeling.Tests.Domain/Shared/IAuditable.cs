using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Types.Net.DomainInterface", Version = "1.0")]

namespace InterfaceModeling.Tests.Domain.Shared
{
    public interface IAuditable
    {
        string CreatedBy { get; }
        DateTime CreatedDate { get; }
        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        string DescribeAudit()
        {
            return $"Created by {CreatedBy} on {CreatedDate:yyyy-MM-dd}";
        }
    }
}