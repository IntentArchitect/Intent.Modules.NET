using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.Batch;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.UrgentImportOrderNumbers
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class UrgentImportOrderNumbersCommandHandler : BatchCommandHandler<int>, ICommandHandler<UrgentImportOrderNumbersCommand, int>
    {
        [IntentManaged(Mode.Merge)]
        public UrgentImportOrderNumbersCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<int> Handle(UrgentImportOrderNumbersCommand request, CancellationToken cancellationToken)
        {
            // Test fixture: the closed use's own field is checked here, before the shared batch logic runs
            if (request.Priority <= 0)
            {
                throw new InvalidOperationException("Priority must be positive.");
            }

            return await base.Handle(request, cancellationToken);
        }
    }
}