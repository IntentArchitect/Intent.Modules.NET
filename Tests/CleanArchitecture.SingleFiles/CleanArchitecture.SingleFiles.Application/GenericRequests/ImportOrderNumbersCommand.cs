using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.SingleFiles.Application.Common.Interfaces;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.SingleFiles.Application.GenericRequests
{
    public class ImportOrderNumbersCommand : BatchCommand<int>, IRequest<int>, ICommand
    {
        public ImportOrderNumbersCommand(List<int> items) : base(items)
        {
        }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ImportOrderNumbersCommandHandler : BatchCommandHandler<int>, IRequestHandler<ImportOrderNumbersCommand, int>
    {
        [IntentManaged(Mode.Merge)]
        public ImportOrderNumbersCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<int> Handle(ImportOrderNumbersCommand request, CancellationToken cancellationToken)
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