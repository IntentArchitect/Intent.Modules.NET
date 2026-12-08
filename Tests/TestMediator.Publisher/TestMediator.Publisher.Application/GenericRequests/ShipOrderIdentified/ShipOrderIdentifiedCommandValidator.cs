using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using TestMediator.Publisher.Application.GenericRequests.Identified;
using TestMediator.Publisher.Application.GenericRequests.ShipOrder;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.FluentValidation.CommandValidator", Version = "2.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ShipOrderIdentified
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ShipOrderIdentifiedCommandValidator : AbstractValidator<ShipOrderIdentifiedCommand>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderIdentifiedCommandValidator()
        {
            Include(new IdentifiedCommandValidator<ShipOrderCommand, bool>());
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.RequestedBy)
                .NotNull();
        }
    }
}