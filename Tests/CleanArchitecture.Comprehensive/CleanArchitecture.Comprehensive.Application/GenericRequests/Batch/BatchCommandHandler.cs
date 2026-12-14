using System;
using System.Threading;
using System.Threading.Tasks;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandHandler", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Batch
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class BatchCommandHandler<T>
    {
        [IntentManaged(Mode.Merge)]
        protected BatchCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async Task<int> Handle(BatchCommand<T> request, CancellationToken cancellationToken)
        {
            // Test fixture: a collection-typed generic parameter (no constraint); reports how many items it received
            return request.Items.Count;
        }
    }
}