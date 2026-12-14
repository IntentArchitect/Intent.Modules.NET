using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.GetOrderName;
using TestMediator.Publisher.Application.GenericRequests.Identified;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.QueryHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.GetOrderNameIdentified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetOrderNameIdentifiedQueryHandler : IdentifiedQueryHandler<GetOrderNameQuery, string>, IQueryHandler<GetOrderNameIdentifiedQuery, string>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameIdentifiedQueryHandler(ISender sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<string> Handle(GetOrderNameIdentifiedQuery request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }
}