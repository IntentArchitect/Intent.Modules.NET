using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ShipOrder
{
    public class ShipOrderCommand : ICommand<bool>
    {
        public ShipOrderCommand(int orderNumber)
        {
            OrderNumber = orderNumber;
        }

        public int OrderNumber { get; set; }
    }
}