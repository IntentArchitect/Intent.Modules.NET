using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.SingleFiles.Application.Common.Interfaces;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.SingleFiles.Application.GenericRequests
{
    public class ShipOrderIdentifiedCommand : IdentifiedCommand<ShipOrderCommand, bool>, IRequest<bool>, ICommand
    {
        public ShipOrderIdentifiedCommand(ShipOrderCommand command, Guid id, string requestedBy) : base(command, id)
        {
            RequestedBy = requestedBy;
        }

        public string RequestedBy { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ShipOrderIdentifiedCommandHandler : IdentifiedCommandHandler<ShipOrderCommand, bool>, IRequestHandler<ShipOrderIdentifiedCommand, bool>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderIdentifiedCommandHandler(ISender sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<bool> Handle(ShipOrderIdentifiedCommand request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ShipOrderIdentifiedCommandValidator : AbstractValidator<ShipOrderIdentifiedCommand>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderIdentifiedCommandValidator()
        {
            Include(new IdentifiedCommandValidator<ShipOrderCommand, bool>());
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.RequestedBy)
                .NotNull();
        }
    }
}