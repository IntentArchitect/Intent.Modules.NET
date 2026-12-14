using CleanArchitecture.Comprehensive.Application.Common.Interfaces;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.AuditPing
{
    public class AuditPingCommand : IRequest, ICommand
    {
        public AuditPingCommand(string note)
        {
            Note = note;
        }

        public string Note { get; set; }
    }
}