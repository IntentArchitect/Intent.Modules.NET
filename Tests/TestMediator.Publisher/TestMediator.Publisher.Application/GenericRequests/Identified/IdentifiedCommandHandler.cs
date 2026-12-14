using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class IdentifiedCommandHandler<T, R>
        where T : ICommand<R>
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        protected IdentifiedCommandHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async ValueTask<R> Handle(IdentifiedCommand<T, R> request, CancellationToken cancellationToken)
        {
            // Idempotency wrapper: runs the wrapped command (a real implementation checks request.Id first)
            return await _sender.Send(request.Command, cancellationToken);
        }
    }
}
