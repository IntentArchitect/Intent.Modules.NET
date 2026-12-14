using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.AuditPing;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Retry;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.FluentValidation.CommandValidator", Version = "2.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.RetryAuditPing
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