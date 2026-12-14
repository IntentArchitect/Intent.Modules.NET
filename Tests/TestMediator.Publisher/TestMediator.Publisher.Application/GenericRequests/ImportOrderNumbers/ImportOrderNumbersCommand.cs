using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.Batch;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ImportOrderNumbers
{
    public class ImportOrderNumbersCommand : BatchCommand<int>, ICommand<int>
    {
        public ImportOrderNumbersCommand(List<int> items) : base(items)
        {
        }
    }
}