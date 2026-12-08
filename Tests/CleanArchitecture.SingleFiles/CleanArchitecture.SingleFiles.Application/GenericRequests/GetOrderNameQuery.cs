using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.SingleFiles.Application.Common.Interfaces;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryModels", Version = "1.0")]

namespace CleanArchitecture.SingleFiles.Application.GenericRequests
{
    public class GetOrderNameQuery : IRequest<string>, IQuery
    {
        public GetOrderNameQuery(int orderNumber)
        {
            OrderNumber = orderNumber;
        }

        public int OrderNumber { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetOrderNameQueryHandler : IRequestHandler<GetOrderNameQuery, string>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameQueryHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<string> Handle(GetOrderNameQuery request, CancellationToken cancellationToken)
        {
            // Test fixture: the inner query an IdentifiedQuery<GetOrderNameQuery, string> wraps
            return $"Order {request.OrderNumber}";
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class GetOrderNameQueryValidator : AbstractValidator<GetOrderNameQuery>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameQueryValidator()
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