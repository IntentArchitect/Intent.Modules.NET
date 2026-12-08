using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Identified;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrder;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrderIdentified
{
    public class ShipOrderIdentifiedCommand : IdentifiedCommand<ShipOrderCommand, bool>
    {
        public ShipOrderIdentifiedCommand(ShipOrderCommand command, Guid id, string requestedBy) : base(command, id)
        {
            RequestedBy = requestedBy;
        }

        public string RequestedBy { get; set; }
    }
}