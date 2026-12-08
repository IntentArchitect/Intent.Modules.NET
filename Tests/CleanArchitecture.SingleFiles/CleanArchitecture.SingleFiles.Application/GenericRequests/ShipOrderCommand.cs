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
    public class ShipOrderCommand : IRequest<bool>, ICommand
    {
        public ShipOrderCommand(int orderNumber)
        {
            OrderNumber = orderNumber;
        }

        public int OrderNumber { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ShipOrderCommandHandler : IRequestHandler<ShipOrderCommand, bool>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<bool> Handle(ShipOrderCommand request, CancellationToken cancellationToken)
        {
            // Test fixture: the inner command an IdentifiedCommand<ShipOrderCommand, bool> wraps
            return request.OrderNumber > 0;
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ShipOrderCommandValidator : AbstractValidator<ShipOrderCommand>
    {
        [IntentManaged(Mode.Merge)]
        public ShipOrderCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}