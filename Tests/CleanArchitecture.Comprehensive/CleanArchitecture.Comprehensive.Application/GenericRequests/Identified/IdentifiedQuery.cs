using System;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryModels", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Identified
{
    public class IdentifiedQuery<T, R>
        where T : IRequest<R>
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