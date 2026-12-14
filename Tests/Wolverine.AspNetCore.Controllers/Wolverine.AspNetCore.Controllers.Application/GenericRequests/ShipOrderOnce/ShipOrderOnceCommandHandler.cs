using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrder;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrderIdentified;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrderOnce
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ShipOrderOnceCommandHandler
    {
        private readonly Wolverine.IMessageBus _bus;

        [IntentManaged(Mode.Merge)]
        public ShipOrderOnceCommandHandler(Wolverine.IMessageBus bus)
        {
            _bus = bus;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<bool> Handle(ShipOrderOnceCommand request, CancellationToken cancellationToken)
        {
            // Invokes the closed use: the inherited fields (Command, Id) first, then its own (RequestedBy)
            var command = new ShipOrderIdentifiedCommand(
                command: new ShipOrderCommand(request.OrderNumber),
                id: request.RequestId,
                requestedBy: request.RequestedBy);
            return await _bus.InvokeAsync<bool>(command, cancellationToken);
        }
    }
}