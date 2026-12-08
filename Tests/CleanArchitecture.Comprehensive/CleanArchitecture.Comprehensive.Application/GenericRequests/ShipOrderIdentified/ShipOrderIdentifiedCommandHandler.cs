using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Identified;
using CleanArchitecture.Comprehensive.Application.GenericRequests.ShipOrder;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandHandler", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.ShipOrderIdentified
{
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
}
