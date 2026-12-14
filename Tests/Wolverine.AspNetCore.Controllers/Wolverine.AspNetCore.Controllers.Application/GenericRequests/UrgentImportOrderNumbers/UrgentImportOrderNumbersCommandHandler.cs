using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Batch;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.UrgentImportOrderNumbers
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class UrgentImportOrderNumbersCommandHandler : BatchCommandHandler<int>
    {
        [IntentManaged(Mode.Merge)]
        public UrgentImportOrderNumbersCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<int> Handle(UrgentImportOrderNumbersCommand request, CancellationToken cancellationToken)
        {
            if (request.Priority <= 0)
            {
                throw new InvalidOperationException("Priority must be positive.");
            }

            return await base.Handle(request, cancellationToken);
        }
    }
}