using System;
using CleanArchitecture.Comprehensive.Application.Common.Interfaces;
using CleanArchitecture.Comprehensive.Application.GenericRequests.GetOrderName;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Identified;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryModels", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.GetOrderNameIdentified
{
    public class GetOrderNameIdentifiedQuery : IdentifiedQuery<GetOrderNameQuery, string>, IRequest<string>, IQuery
    {
        public GetOrderNameIdentifiedQuery(GetOrderNameQuery query, Guid id) : base(query, id)
        {
        }
    }
}