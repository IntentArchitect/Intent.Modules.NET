using System;
using System.Threading;
using System.Threading.Tasks;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryHandler", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class IdentifiedQueryHandler<T, R>
        where T : IRequest<R>
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        protected IdentifiedQueryHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async Task<R> Handle(IdentifiedQuery<T, R> request, CancellationToken cancellationToken)
        {
            return await _sender.Send(request.Query, cancellationToken);
        }
    }
}
