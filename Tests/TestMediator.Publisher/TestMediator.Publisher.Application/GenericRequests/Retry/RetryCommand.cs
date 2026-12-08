using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.Retry
{
    public class RetryCommand<T>
        where T : ICommand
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