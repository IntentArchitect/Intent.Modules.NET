using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.Identified;
using TestMediator.Publisher.Application.GenericRequests.ShipOrder;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ShipOrderIdentified
{
    public class ShipOrderIdentifiedCommand : IdentifiedCommand<ShipOrderCommand, bool>, ICommand<bool>
    {
        public ShipOrderIdentifiedCommand(ShipOrderCommand command, Guid id, string requestedBy) : base(command, id)
        {
            RequestedBy = requestedBy;
        }

        public string RequestedBy { get; set; }
    }
}