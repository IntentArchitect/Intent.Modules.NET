using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Consolidated.Application.GenericRequests
{
    public class ShipOrderCommand : ICommand<bool>
    {
        public ShipOrderCommand(int orderNumber)
        {
            OrderNumber = orderNumber;
        }

        public int OrderNumber { get; set; }
    }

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

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ShipOrderCommandValidator : AbstractValidator<ShipOrderCommand>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}