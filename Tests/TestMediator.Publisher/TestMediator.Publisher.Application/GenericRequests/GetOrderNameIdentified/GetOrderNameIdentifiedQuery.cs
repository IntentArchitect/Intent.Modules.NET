using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.Publisher.Application.GenericRequests.GetOrderName;
using TestMediator.Publisher.Application.GenericRequests.Identified;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.QueryModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.GetOrderNameIdentified
{
    public class GetOrderNameIdentifiedQuery : IdentifiedQuery<GetOrderNameQuery, string>, IQuery<string>
    {
        public GetOrderNameIdentifiedQuery(GetOrderNameQuery query, Guid id) : base(query, id)
        {
        }
    }
}