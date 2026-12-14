using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.FluentValidation.CommandValidator", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.AuditPing
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class AuditPingCommandValidator : AbstractValidator<AuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public AuditPingCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Note)
                .NotNull();
        }
    }
}