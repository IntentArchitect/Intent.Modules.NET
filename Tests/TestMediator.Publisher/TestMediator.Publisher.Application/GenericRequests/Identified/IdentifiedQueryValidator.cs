using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.FluentValidation.QueryValidator", Version = "2.0")]

namespace TestMediator.Publisher.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class IdentifiedQueryValidator<T, R> : AbstractValidator<IdentifiedQuery<T, R>>
        where T : IQuery<R>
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