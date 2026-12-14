using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.AuditPing;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Retry;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandHandler", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.RetryAuditPing
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class RetryAuditPingCommandHandler : RetryCommandHandler<AuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public RetryAuditPingCommandHandler(Wolverine.IMessageBus sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task Handle(RetryAuditPingCommand request, CancellationToken cancellationToken)
        {
            await base.Handle(request, cancellationToken);
        }
    }
}