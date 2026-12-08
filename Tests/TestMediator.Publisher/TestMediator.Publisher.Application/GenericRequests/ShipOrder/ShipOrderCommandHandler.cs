using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ShipOrder
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ShipOrderCommandHandler : ICommandHandler<ShipOrderCommand, bool>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<bool> Handle(ShipOrderCommand request, CancellationToken cancellationToken)
        {
            // Test fixture: the inner command an IdentifiedCommand<ShipOrderCommand, bool> wraps
            return request.OrderNumber > 0;
        }
    }
}