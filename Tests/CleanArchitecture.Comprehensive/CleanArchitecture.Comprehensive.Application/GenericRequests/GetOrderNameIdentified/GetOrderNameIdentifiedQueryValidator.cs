using CleanArchitecture.Comprehensive.Application.GenericRequests.GetOrderName;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Identified;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.FluentValidation.QueryValidator", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.GetOrderNameIdentified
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
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Depends on user code")]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}