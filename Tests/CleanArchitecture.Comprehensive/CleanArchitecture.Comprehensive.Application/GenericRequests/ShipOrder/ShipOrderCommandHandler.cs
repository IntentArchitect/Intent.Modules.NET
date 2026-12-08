using System;
using System.Threading;
using System.Threading.Tasks;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandHandler", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.ShipOrder
{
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
}