using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.QueryModels", Version = "1.0")]

namespace TestMediator.Publisher.Application.GenericRequests.Identified
{
    public class IdentifiedQuery<T, R>
        where T : IQuery<R>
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