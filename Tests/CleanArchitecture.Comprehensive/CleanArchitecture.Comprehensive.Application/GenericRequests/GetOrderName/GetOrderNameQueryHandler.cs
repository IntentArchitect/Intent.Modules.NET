using System;
using System.Threading;
using System.Threading.Tasks;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryHandler", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.GetOrderName
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetOrderNameQueryHandler : IRequestHandler<GetOrderNameQuery, string>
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