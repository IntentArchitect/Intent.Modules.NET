using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.AuditPing;
using TestMediator.Publisher.Application.GenericRequests.Retry;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.RetryAuditPing
{
    public class RetryAuditPingCommand : RetryCommand<AuditPingCommand>, ICommand
    {
        public RetryAuditPingCommand(AuditPingCommand command, int attempts) : base(command, attempts)
        {
        }
    }
}