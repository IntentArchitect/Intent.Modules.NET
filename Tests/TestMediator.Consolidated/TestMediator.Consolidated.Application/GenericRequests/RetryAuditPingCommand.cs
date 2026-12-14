using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Consolidated.Application.GenericRequests
{
    public class RetryAuditPingCommand : RetryCommand<AuditPingCommand>, ICommand
    {
        public RetryAuditPingCommand(AuditPingCommand command, int attempts) : base(command, attempts)
        {
        }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class RetryAuditPingCommandHandler : RetryCommandHandler<AuditPingCommand>, ICommandHandler<RetryAuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public RetryAuditPingCommandHandler(ISender sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<Unit> Handle(RetryAuditPingCommand request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }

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