using CleanArchitecture.Comprehensive.Application.GenericRequests.AuditPing;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Retry;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.FluentValidation.CommandValidator", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.RetryAuditPing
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
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Depends on user code")]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}