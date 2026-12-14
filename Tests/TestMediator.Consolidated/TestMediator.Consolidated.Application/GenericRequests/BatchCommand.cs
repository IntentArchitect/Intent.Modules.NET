using FluentValidation;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Consolidated.Application.GenericRequests
{
    public class BatchCommand<T>
    {
        public BatchCommand(List<T> items)
        {
            Items = items;
        }

        public List<T> Items { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public abstract class BatchCommandHandler<T>
    {
        [IntentManaged(Mode.Merge)]
        protected BatchCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected async ValueTask<int> Handle(BatchCommand<T> request, CancellationToken cancellationToken)
        {
            // Test fixture: a collection-typed generic parameter (no constraint); reports how many items it received
            return request.Items.Count;
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class BatchCommandValidator<T> : AbstractValidator<BatchCommand<T>>
    {
        [IntentManaged(Mode.Merge)]
        public BatchCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Items)
                .NotNull();
        }
    }
}