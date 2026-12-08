using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.Identified;
using TestMediator.Publisher.Application.GenericRequests.ShipOrder;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ShipOrderIdentified
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ShipOrderIdentifiedCommandHandler : IdentifiedCommandHandler<ShipOrderCommand, bool>, ICommandHandler<ShipOrderIdentifiedCommand, bool>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderIdentifiedCommandHandler(ISender sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<bool> Handle(ShipOrderIdentifiedCommand request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }
}