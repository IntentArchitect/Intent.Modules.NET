using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.QueryHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.GetOrderName
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetOrderNameQueryHandler
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameQueryHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<string> Handle(GetOrderNameQuery request, CancellationToken cancellationToken)
        {
            // Test fixture: the inner query an IdentifiedQuery<GetOrderNameQuery, string> wraps
            return $"Order {request.OrderNumber}";
        }
    }
}