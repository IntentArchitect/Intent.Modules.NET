using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Batch;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.FluentValidation.CommandValidator", Version = "2.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.UrgentImportOrderNumbers
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class UrgentImportOrderNumbersCommandValidator : AbstractValidator<UrgentImportOrderNumbersCommand>
    {
        [IntentManaged(Mode.Merge)]
        public UrgentImportOrderNumbersCommandValidator()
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