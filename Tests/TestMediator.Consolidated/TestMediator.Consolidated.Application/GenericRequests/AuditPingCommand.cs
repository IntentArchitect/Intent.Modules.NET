using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Consolidated.Application.GenericRequests
{
    public class AuditPingCommand : ICommand
    {
        public AuditPingCommand(string note)
        {
            Note = note;
        }

        public string Note { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class AuditPingCommandHandler : ICommandHandler<AuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public AuditPingCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<Unit> Handle(AuditPingCommand request, CancellationToken cancellationToken)
        {
            // Test fixture: the void inner command a RetryCommand<AuditPingCommand> wraps
            return Unit.Value;
        }
    }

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