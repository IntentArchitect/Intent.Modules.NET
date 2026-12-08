using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Batch;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.UrgentImportOrderNumbers
{
    public class UrgentImportOrderNumbersCommand : BatchCommand<int>
    {
        public UrgentImportOrderNumbersCommand(List<int> items, int priority) : base(items)
        {
            Priority = priority;
        }

        public int Priority { get; set; }
    }
}