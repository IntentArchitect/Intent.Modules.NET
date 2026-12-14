using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.QueryHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class IdentifiedQueryHandler<T, R>
        where T : IQuery<R>
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        protected IdentifiedQueryHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async ValueTask<R> Handle(IdentifiedQuery<T, R> request, CancellationToken cancellationToken)
        {
            return await _sender.Send(request.Query, cancellationToken);
        }
    }
}
