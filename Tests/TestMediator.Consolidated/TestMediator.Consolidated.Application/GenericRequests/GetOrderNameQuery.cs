using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.QueryModels", Version = "1.0")]

namespace TestMediator.Consolidated.Application.GenericRequests
{
    public class GetOrderNameQuery : IQuery<string>
    {
        public GetOrderNameQuery(int orderNumber)
        {
            OrderNumber = orderNumber;
        }

        public int OrderNumber { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetOrderNameQueryHandler : IQueryHandler<GetOrderNameQuery, string>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameQueryHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<string> Handle(GetOrderNameQuery request, CancellationToken cancellationToken)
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