using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.FluentValidation.CommandValidator", Version = "2.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class IdentifiedCommandValidator<T, R> : AbstractValidator<IdentifiedCommand<T, R>>
    {
        [IntentManaged(Mode.Merge)]
        public IdentifiedCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Command)
                .NotNull();

            RuleFor(v => v.Id)
                .NotEmpty();
        }
    }
}