using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Batch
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
            // Test fixture: a collection-typed generic parameter; reports how many items it received
            return request.Items.Count;
        }
    }
}