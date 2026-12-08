using CleanArchitecture.Comprehensive.Application.Common.Interfaces;
using CleanArchitecture.Comprehensive.Application.GenericRequests.AuditPing;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Retry;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.RetryAuditPing
{
    public class RetryAuditPingCommand : RetryCommand<AuditPingCommand>, IRequest, ICommand
    {
        public RetryAuditPingCommand(AuditPingCommand command, int attempts) : base(command, attempts)
        {
        }
    }
}