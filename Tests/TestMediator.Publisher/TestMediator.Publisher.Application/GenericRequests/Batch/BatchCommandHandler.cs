using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.Batch
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class BatchCommandHandler<T>
    {
        [IntentManaged(Mode.Merge)]
        protected BatchCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async ValueTask<int> Handle(BatchCommand<T> request, CancellationToken cancellationToken)
        {
            // Test fixture: a collection-typed generic parameter (no constraint); reports how many items it received
            return request.Items.Count;
        }
    }
}