using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.FluentValidation.CommandValidator", Version = "2.0")]

namespace TestMediator.Publisher.Application.GenericRequests.Retry
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class RetryCommandValidator<T> : AbstractValidator<RetryCommand<T>>
        where T : ICommand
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