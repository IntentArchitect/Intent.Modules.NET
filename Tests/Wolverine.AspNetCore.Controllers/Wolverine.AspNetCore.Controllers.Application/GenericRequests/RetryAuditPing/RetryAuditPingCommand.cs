using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.AuditPing;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Retry;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.RetryAuditPing
{
    public class RetryAuditPingCommand : RetryCommand<AuditPingCommand>
    {
        public RetryAuditPingCommand(AuditPingCommand command, int attempts) : base(command, attempts)
        {
        }
    }
}