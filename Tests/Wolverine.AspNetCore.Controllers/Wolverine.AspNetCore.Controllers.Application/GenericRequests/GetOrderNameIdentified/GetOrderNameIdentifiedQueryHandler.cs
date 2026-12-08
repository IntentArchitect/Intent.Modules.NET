using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.GetOrderName;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Identified;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.QueryHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.GetOrderNameIdentified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetOrderNameIdentifiedQueryHandler : IdentifiedQueryHandler<GetOrderNameQuery, string>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameIdentifiedQueryHandler(Wolverine.IMessageBus sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<string> Handle(GetOrderNameIdentifiedQuery request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }
}