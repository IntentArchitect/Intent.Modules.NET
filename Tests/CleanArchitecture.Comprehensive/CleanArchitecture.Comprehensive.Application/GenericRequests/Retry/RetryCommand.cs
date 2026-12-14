using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Retry
{
    public class RetryCommand<T>
        where T : IRequest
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