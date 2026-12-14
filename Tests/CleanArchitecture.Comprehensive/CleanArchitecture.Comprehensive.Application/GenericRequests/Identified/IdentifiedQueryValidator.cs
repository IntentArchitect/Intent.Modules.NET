using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.FluentValidation.QueryValidator", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class IdentifiedQueryValidator<T, R> : AbstractValidator<IdentifiedQuery<T, R>>
        where T : IRequest<R>
    {
        [IntentManaged(Mode.Merge)]
        public IdentifiedQueryValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Query)
                .NotNull();
        }
    }
}