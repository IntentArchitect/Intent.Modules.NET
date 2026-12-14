using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.Batch;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ImportOrderNumbers
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ImportOrderNumbersCommandHandler : BatchCommandHandler<int>, ICommandHandler<ImportOrderNumbersCommand, int>
    {
        [IntentManaged(Mode.Merge)]
        public ImportOrderNumbersCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<int> Handle(ImportOrderNumbersCommand request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }
}