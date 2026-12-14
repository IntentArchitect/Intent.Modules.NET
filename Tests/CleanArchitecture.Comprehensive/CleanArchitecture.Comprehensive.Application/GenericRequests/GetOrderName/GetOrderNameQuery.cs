using CleanArchitecture.Comprehensive.Application.Common.Interfaces;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryModels", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.GetOrderName
{
    public class GetOrderNameQuery : IRequest<string>, IQuery
    {
        public GetOrderNameQuery(int orderNumber)
        {
            OrderNumber = orderNumber;
        }

        public int OrderNumber { get; set; }
    }
}