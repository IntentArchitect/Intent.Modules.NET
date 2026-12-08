using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.FluentValidation.CommandValidator", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Batch
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class BatchCommandValidator<T> : AbstractValidator<BatchCommand<T>>
    {
        [IntentManaged(Mode.Merge)]
        public BatchCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Items)
                .NotNull();
        }
    }
}