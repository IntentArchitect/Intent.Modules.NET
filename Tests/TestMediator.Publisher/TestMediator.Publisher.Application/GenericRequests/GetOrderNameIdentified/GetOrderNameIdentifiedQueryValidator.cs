using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using TestMediator.Publisher.Application.GenericRequests.GetOrderName;
using TestMediator.Publisher.Application.GenericRequests.Identified;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.FluentValidation.QueryValidator", Version = "2.0")]

namespace TestMediator.Publisher.Application.GenericRequests.GetOrderNameIdentified
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class GetOrderNameIdentifiedQueryValidator : AbstractValidator<GetOrderNameIdentifiedQuery>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameIdentifiedQueryValidator()
        {
            Include(new IdentifiedQueryValidator<GetOrderNameQuery, string>());
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}