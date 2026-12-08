using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Consolidated.Application.GenericRequests
{
    public class ShipOrderOnceCommand : ICommand<bool>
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
    public class ShipOrderOnceCommandHandler : ICommandHandler<ShipOrderOnceCommand, bool>
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        public ShipOrderOnceCommandHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<bool> Handle(ShipOrderOnceCommand request, CancellationToken cancellationToken)
        {
            // Sends the closed use, filling its inherited fields (Command, Id) and then its own (RequestedBy)
            return await _sender.Send(new ShipOrderIdentifiedCommand(
                command: new ShipOrderCommand(request.OrderNumber),
                id: request.RequestId,
                requestedBy: request.RequestedBy), cancellationToken);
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