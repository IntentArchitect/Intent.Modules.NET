using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.FluentValidation.CommandValidator", Version = "2.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.ShipOrderOnce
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