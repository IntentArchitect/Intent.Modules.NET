using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.Batch;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.UrgentImportOrderNumbers
{
    public class UrgentImportOrderNumbersCommand : BatchCommand<int>, ICommand<int>
    {
        public UrgentImportOrderNumbersCommand(List<int> items, int priority) : base(items)
        {
            Priority = priority;
        }

        public int Priority { get; set; }
    }
}