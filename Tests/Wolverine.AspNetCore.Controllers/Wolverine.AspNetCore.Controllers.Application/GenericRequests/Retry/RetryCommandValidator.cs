using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.FluentValidation.CommandValidator", Version = "2.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Retry
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class RetryCommandValidator<T> : AbstractValidator<RetryCommand<T>>
    {
        [IntentManaged(Mode.Merge)]
        public RetryCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Command)
                .NotNull();
        }
    }
}