using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Comprehensive.Application.GenericRequests.GetOrderName;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Identified;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryHandler", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.GetOrderNameIdentified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetOrderNameIdentifiedQueryHandler : IdentifiedQueryHandler<GetOrderNameQuery, string>, IRequestHandler<GetOrderNameIdentifiedQuery, string>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameIdentifiedQueryHandler(ISender sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<string> Handle(GetOrderNameIdentifiedQuery request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }
}