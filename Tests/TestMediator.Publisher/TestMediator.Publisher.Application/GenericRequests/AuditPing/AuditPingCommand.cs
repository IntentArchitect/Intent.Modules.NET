using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.AuditPing
{
    public class AuditPingCommand : ICommand
    {
        public AuditPingCommand(string note)
        {
            Note = note;
        }

        public string Note { get; set; }
    }
}