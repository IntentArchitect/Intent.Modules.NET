using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.Common.Interfaces;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.AuditPing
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