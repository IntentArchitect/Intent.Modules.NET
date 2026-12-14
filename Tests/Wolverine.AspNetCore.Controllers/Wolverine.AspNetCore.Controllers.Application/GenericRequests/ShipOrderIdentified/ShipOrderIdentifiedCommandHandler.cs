using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Identified;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrder;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrderIdentified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ShipOrderIdentifiedCommandHandler : IdentifiedCommandHandler<ShipOrderCommand, bool>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderIdentifiedCommandHandler(Wolverine.IMessageBus sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<bool> Handle(ShipOrderIdentifiedCommand request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }
}