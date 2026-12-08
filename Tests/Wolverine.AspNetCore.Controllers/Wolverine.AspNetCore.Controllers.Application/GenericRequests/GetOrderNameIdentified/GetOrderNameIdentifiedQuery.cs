using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.GetOrderName;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Identified;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.QueryModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.GetOrderNameIdentified
{
    public class GetOrderNameIdentifiedQuery : IdentifiedQuery<GetOrderNameQuery, string>
    {
        public GetOrderNameIdentifiedQuery(GetOrderNameQuery query, Guid id) : base(query, id)
        {
        }
    }
}