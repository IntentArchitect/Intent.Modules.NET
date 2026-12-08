using CleanArchitecture.Comprehensive.Application.GenericRequests.Batch;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.FluentValidation.CommandValidator", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.ImportOrderNumbers
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ImportOrderNumbersCommandValidator : AbstractValidator<ImportOrderNumbersCommand>
    {
        [IntentManaged(Mode.Merge)]
        public ImportOrderNumbersCommandValidator()
        {
            Include(new BatchCommandValidator<int>());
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