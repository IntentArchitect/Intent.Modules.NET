using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.FluentValidation.QueryValidator", Version = "2.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.GetOrderName
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class GetOrderNameQueryValidator : AbstractValidator<GetOrderNameQuery>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameQueryValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}