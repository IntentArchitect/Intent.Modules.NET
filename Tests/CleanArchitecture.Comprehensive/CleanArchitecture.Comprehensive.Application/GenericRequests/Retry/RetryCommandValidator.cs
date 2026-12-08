using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.FluentValidation.CommandValidator", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Retry
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class RetryCommandValidator<T> : AbstractValidator<RetryCommand<T>>
        where T : IRequest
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