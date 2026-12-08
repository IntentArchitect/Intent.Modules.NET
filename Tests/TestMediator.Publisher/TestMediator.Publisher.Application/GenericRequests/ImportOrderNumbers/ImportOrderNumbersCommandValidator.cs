using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using TestMediator.Publisher.Application.GenericRequests.Batch;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.FluentValidation.CommandValidator", Version = "2.0")]

namespace TestMediator.Publisher.Application.GenericRequests.ImportOrderNumbers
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
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}