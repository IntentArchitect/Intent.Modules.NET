using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.Common.Interfaces;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Retry
{
    public class RetryCommand<T> : ICommand
    {
        public RetryCommand(T command, int attempts)
        {
            Command = command;
            Attempts = attempts;
        }

        public T Command { get; set; }
        public int Attempts { get; set; }
    }
}