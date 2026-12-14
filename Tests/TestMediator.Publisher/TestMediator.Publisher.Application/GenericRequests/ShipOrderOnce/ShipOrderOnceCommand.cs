using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ShipOrderOnce
{
    public class ShipOrderOnceCommand : ICommand<bool>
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