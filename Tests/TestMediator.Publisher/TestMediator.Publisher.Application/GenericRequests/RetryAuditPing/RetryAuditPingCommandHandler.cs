using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.AuditPing;
using TestMediator.Publisher.Application.GenericRequests.Retry;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandHandler", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.RetryAuditPing
{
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
}