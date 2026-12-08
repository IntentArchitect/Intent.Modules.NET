using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using TestMediator.Publisher.Application.GenericRequests.AuditPing;
using TestMediator.Publisher.Application.GenericRequests.Retry;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.FluentValidation.CommandValidator", Version = "2.0")]

namespace TestMediator.Publisher.Application.GenericRequests.RetryAuditPing
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class RetryAuditPingCommandValidator : AbstractValidator<RetryAuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public RetryAuditPingCommandValidator()
        {
            Include(new RetryCommandValidator<AuditPingCommand>());
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}