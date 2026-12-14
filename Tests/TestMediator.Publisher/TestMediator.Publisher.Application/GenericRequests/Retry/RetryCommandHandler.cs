using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.Retry
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class RetryCommandHandler<T>
        where T : ICommand
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        protected RetryCommandHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async ValueTask<Unit> Handle(RetryCommand<T> request, CancellationToken cancellationToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await _sender.Send(request.Command, cancellationToken);
                    return Unit.Value;
                }
                catch when (attempt < request.Attempts)
                {
                    // Retry until the attempts run out; the last failure propagates
                }
            }
        }
    }
}
