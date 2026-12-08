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
    public class GetOrderNameIdentifiedQuery : IdentifiedQuery<GetOrderNameQuery, string>, IRequest<string>, IQuery
    {
        public GetOrderNameIdentifiedQuery(GetOrderNameQuery query, Guid id) : base(query, id)
        {
        }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetOrderNameIdentifiedQueryHandler : IdentifiedQueryHandler<GetOrderNameQuery, string>, IRequestHandler<GetOrderNameIdentifiedQuery, string>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameIdentifiedQueryHandler(ISender sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<string> Handle(GetOrderNameIdentifiedQuery request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class GetOrderNameIdentifiedQueryValidator : AbstractValidator<GetOrderNameIdentifiedQuery>
    {
        [IntentManaged(Mode.Merge)]
        public GetOrderNameIdentifiedQueryValidator()
        {
            Include(new IdentifiedQueryValidator<GetOrderNameQuery, string>());
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}