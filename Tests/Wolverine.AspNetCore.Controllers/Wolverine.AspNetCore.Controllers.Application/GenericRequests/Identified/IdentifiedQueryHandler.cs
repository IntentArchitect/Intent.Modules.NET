using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.QueryHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class IdentifiedQueryHandler<T, R>
    {
        private readonly Wolverine.IMessageBus _sender;

        [IntentManaged(Mode.Merge)]
        protected IdentifiedQueryHandler(Wolverine.IMessageBus sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async Task<R> Handle(IdentifiedQuery<T, R> request, CancellationToken cancellationToken)
        {
            return await _sender.InvokeAsync<R>(request.Query!, cancellationToken);
        }
    }
}
