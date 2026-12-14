using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.Common.Interfaces;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.QueryModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Identified
{
    public class IdentifiedQuery<T, R> : IQuery
    {
        public IdentifiedQuery(T query, Guid id)
        {
            Query = query;
            Id = id;
        }

        public T Query { get; set; }
        public Guid Id { get; set; }
    }
}