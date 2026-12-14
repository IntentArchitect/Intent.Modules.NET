using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.QueryHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.GetOrderName
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetOrderNameQueryHandler : IQueryHandler<GetOrderNameQuery, string>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameQueryHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<string> Handle(GetOrderNameQuery request, CancellationToken cancellationToken)
        {
            // Test fixture: the inner query an IdentifiedQuery<GetOrderNameQuery, string> wraps
            return $"Order {request.OrderNumber}";
        }
    }
}