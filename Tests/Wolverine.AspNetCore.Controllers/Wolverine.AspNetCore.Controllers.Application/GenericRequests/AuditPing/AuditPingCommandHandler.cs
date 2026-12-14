using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.AuditPing
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class AuditPingCommandHandler
    {
        [IntentManaged(Mode.Merge)]
        public AuditPingCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task Handle(AuditPingCommand request, CancellationToken cancellationToken)
        {
            // Test fixture: the void inner command a RetryCommand<AuditPingCommand> wraps
        }
    }
}