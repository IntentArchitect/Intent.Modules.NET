using System;
using System.Threading;
using System.Threading.Tasks;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandHandler", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class IdentifiedCommandHandler<T, R>
        where T : IRequest<R>
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        protected IdentifiedCommandHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async Task<R> Handle(IdentifiedCommand<T, R> request, CancellationToken cancellationToken)
        {
            // Idempotency wrapper: runs the wrapped command (a real implementation checks request.Id first)
            return await _sender.Send(request.Command, cancellationToken);
        }
    }
}
