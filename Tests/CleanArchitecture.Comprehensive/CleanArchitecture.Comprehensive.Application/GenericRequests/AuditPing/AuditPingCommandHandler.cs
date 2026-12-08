using System;
using System.Threading;
using System.Threading.Tasks;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandHandler", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.AuditPing
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class AuditPingCommandHandler : IRequestHandler<AuditPingCommand>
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