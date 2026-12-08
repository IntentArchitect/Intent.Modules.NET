using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrder
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ShipOrderCommandHandler
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<bool> Handle(ShipOrderCommand request, CancellationToken cancellationToken)
        {
            // Test fixture: the inner command an IdentifiedCommand<ShipOrderCommand, bool> wraps
            return request.OrderNumber > 0;
        }
    }
}