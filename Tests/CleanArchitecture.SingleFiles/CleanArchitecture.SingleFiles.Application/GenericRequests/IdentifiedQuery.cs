using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryModels", Version = "1.0")]

namespace CleanArchitecture.SingleFiles.Application.GenericRequests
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

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class IdentifiedQueryHandler<T, R>
        where T : IRequest<R>
    {
        private readonly ISender _sender;

        [IntentManaged(Mode.Merge)]
        protected IdentifiedQueryHandler(ISender sender)
        {
            _sender = sender;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async Task<R> Handle(IdentifiedQuery<T, R> request, CancellationToken cancellationToken)
        {
            return await _sender.Send(request.Query, cancellationToken);
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class IdentifiedQueryValidator<T, R> : AbstractValidator<IdentifiedQuery<T, R>>
        where T : IRequest<R>
    {
        [IntentManaged(Mode.Merge)]
        public IdentifiedQueryValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Query)
                .NotNull();
        }
    }
}