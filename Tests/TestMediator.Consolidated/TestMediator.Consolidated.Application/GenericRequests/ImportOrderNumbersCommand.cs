using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using Mediator;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.CommandModels", Version = "1.0")]

namespace TestMediator.Consolidated.Application.GenericRequests
{
    public class ImportOrderNumbersCommand : BatchCommand<int>, ICommand<int>
    {
        public ImportOrderNumbersCommand(List<int> items) : base(items)
        {
        }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ImportOrderNumbersCommandHandler : BatchCommandHandler<int>, ICommandHandler<ImportOrderNumbersCommand, int>
    {
        [IntentManaged(Mode.Merge)]
        public ImportOrderNumbersCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async ValueTask<int> Handle(ImportOrderNumbersCommand request, CancellationToken cancellationToken)
        {
            return await base.Handle(request, cancellationToken);
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ImportOrderNumbersCommandValidator : AbstractValidator<ImportOrderNumbersCommand>
    {
        [IntentManaged(Mode.Merge)]
        public ImportOrderNumbersCommandValidator()
        {
            Include(new BatchCommandValidator<int>());
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}