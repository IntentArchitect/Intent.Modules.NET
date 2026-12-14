using System;
using System.Threading;
using System.Threading.Tasks;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandHandler", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Retry
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class RetryCommandHandler<T>
        where T : IRequest
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        protected RetryCommandHandler(ISender sender)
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
                    await _sender.Send(request.Command, cancellationToken);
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
