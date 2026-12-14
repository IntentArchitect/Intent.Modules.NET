using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.AuditPing
{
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
}