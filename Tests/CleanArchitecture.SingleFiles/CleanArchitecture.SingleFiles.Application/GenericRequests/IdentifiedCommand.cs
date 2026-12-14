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
    public class IdentifiedCommand<T, R>
        where T : IRequest<R>
    {
        public IdentifiedCommand(T command, Guid id)
        {
            Command = command;
            Id = id;
        }

        public T Command { get; set; }
        public Guid Id { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class IdentifiedCommandHandler<T, R>
        where T : IRequest<R>
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        protected IdentifiedCommandHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async Task<R> Handle(IdentifiedCommand<T, R> request, CancellationToken cancellationToken)
        {
            // Idempotency wrapper: runs the wrapped command (a real implementation checks request.Id first)
            return await _sender.Send(request.Command, cancellationToken);
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class IdentifiedCommandValidator<T, R> : AbstractValidator<IdentifiedCommand<T, R>>
        where T : IRequest<R>
    {
        [IntentManaged(Mode.Merge)]
        public IdentifiedCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Command)
                .NotNull();

            RuleFor(v => v.Id)
                .NotEmpty();
        }
    }
}