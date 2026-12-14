using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.FluentValidation.CommandValidator", Version = "2.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ShipOrderOnce
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ShipOrderOnceCommandValidator : AbstractValidator<ShipOrderOnceCommand>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderOnceCommandValidator()
        {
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