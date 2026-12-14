using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Comprehensive.Application.GenericRequests.AuditPing;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Retry;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandHandler", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.RetryAuditPing
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class RetryAuditPingCommandHandler : RetryCommandHandler<AuditPingCommand>, IRequestHandler<RetryAuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public RetryAuditPingCommandHandler(ISender sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task Handle(RetryAuditPingCommand request, CancellationToken cancellationToken)
        {
            await base.Handle(request, cancellationToken);
        }
    }
}