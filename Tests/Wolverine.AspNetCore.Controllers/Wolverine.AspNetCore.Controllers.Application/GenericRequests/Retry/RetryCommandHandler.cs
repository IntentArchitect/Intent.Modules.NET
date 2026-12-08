using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Retry
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class RetryCommandHandler<T>
    {
        private readonly Wolverine.IMessageBus _sender;

        [IntentManaged(Mode.Merge)]
        protected RetryCommandHandler(Wolverine.IMessageBus sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async Task Handle(RetryCommand<T> request, CancellationToken cancellationToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await _sender.InvokeAsync(request.Command!, cancellationToken);
                    return;
                }
                catch when (attempt < request.Attempts)
                {
                    // Retry until the attempts run out; the last failure propagates
                }
            }
        }
    }
}
