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
    public class ShipOrderOnceCommand : IRequest<bool>, ICommand
    {
        public ShipOrderOnceCommand(int orderNumber, Guid requestId, string requestedBy)
        {
            OrderNumber = orderNumber;
            RequestId = requestId;
            RequestedBy = requestedBy;
        }

        public int OrderNumber { get; set; }
        public Guid RequestId { get; set; }
        public string RequestedBy { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ShipOrderOnceCommandHandler : IRequestHandler<ShipOrderOnceCommand, bool>
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        public ShipOrderOnceCommandHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<bool> Handle(ShipOrderOnceCommand request, CancellationToken cancellationToken)
        {
            // Invokes the closed use: the inherited fields (Command, Id) first, then its own (RequestedBy)
            var shipOrder = new ShipOrderIdentifiedCommand(
                command: new ShipOrderCommand(request.OrderNumber),
                id: request.RequestId,
                requestedBy: request.RequestedBy);
            return await _sender.Send(shipOrder, cancellationToken);
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ShipOrderOnceCommandValidator : AbstractValidator<ShipOrderOnceCommand>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderOnceCommandValidator()
        {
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