using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.ShipOrder;
using TestMediator.Publisher.Application.GenericRequests.ShipOrderIdentified;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ShipOrderOnce
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ShipOrderOnceCommandHandler : ICommandHandler<ShipOrderOnceCommand, bool>
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        public ShipOrderOnceCommandHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<bool> Handle(ShipOrderOnceCommand request, CancellationToken cancellationToken)
        {
            // Invokes the closed use: its inherited fields (Command, Id) first, then its own (RequestedBy)
            var command = new ShipOrderIdentifiedCommand(
                command: new ShipOrderCommand(request.OrderNumber),
                id: request.RequestId,
                requestedBy: request.RequestedBy);
            return await _sender.Send(command, cancellationToken);
        }
    }
}