using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.Common.Interfaces;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrderOnce
{
    public class ShipOrderOnceCommand : ICommand
    {
        public ShipOrderOnceCommand(int orderNumber, Guid requestId, string requestedBy)
        {
            OrderNumber = orderNumber;
            RequestId = requestId;
            RequestedBy = requestedBy;
        }

        public int OrderNumber { get; set; }
        public Guid RequestId { get; set; }
        public string RequestedBy { get; set; }
    }
}