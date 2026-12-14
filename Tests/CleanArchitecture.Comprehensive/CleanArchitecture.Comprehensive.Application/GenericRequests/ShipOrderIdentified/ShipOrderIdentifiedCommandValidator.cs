using CleanArchitecture.Comprehensive.Application.GenericRequests.Identified;
using CleanArchitecture.Comprehensive.Application.GenericRequests.ShipOrder;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.FluentValidation.CommandValidator", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.ShipOrderIdentified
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