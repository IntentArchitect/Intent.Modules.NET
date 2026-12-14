using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class IdentifiedCommandHandler<T, R>
    {
        private readonly Wolverine.IMessageBus _sender;

        [IntentManaged(Mode.Merge)]
        protected IdentifiedCommandHandler(Wolverine.IMessageBus sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async Task<R> Handle(IdentifiedCommand<T, R> request, CancellationToken cancellationToken)
        {
            // Idempotency wrapper: runs the wrapped command (a real implementation checks request.Id first)
            return await _sender.InvokeAsync<R>(request.Command!, cancellationToken);
        }
    }
}
