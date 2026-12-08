using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.SingleFiles.Application.GenericRequests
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

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class RetryCommandHandler<T>
        where T : IRequest
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        protected RetryCommandHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async Task Handle(RetryCommand<T> request, CancellationToken cancellationToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await _sender.Send(request.Command, cancellationToken);
                    return;
                }
                catch when (attempt < request.Attempts)
                {
                    // Retry until the attempts run out; the last failure propagates
                }
            }
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class RetryCommandValidator<T> : AbstractValidator<RetryCommand<T>>
        where T : IRequest
    {
        [IntentManaged(Mode.Merge)]
        public RetryCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Command)
                .NotNull();
        }
    }
}