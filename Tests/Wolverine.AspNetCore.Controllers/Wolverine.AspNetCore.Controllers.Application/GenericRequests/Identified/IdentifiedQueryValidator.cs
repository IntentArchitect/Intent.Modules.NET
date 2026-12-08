using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.FluentValidation.QueryValidator", Version = "2.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Identified
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class IdentifiedQueryValidator<T, R> : AbstractValidator<IdentifiedQuery<T, R>>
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