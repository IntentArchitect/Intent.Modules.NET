using System;
using CleanArchitecture.Comprehensive.Application.Common.Interfaces;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Identified;
using CleanArchitecture.Comprehensive.Application.GenericRequests.ShipOrder;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.ShipOrderIdentified
{
    public class ShipOrderIdentifiedCommand : IdentifiedCommand<ShipOrderCommand, bool>, IRequest<bool>, ICommand
    {
        public ShipOrderIdentifiedCommand(ShipOrderCommand command, Guid id, string requestedBy) : base(command, id)
        {
            RequestedBy = requestedBy;
        }

        public string RequestedBy { get; set; }
    }
}