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
    public class UrgentImportOrderNumbersCommand : BatchCommand<int>, IRequest<int>, ICommand
    {
        public UrgentImportOrderNumbersCommand(List<int> items, int priority) : base(items)
        {
            Priority = priority;
        }

        public int Priority { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class UrgentImportOrderNumbersCommandHandler : BatchCommandHandler<int>, IRequestHandler<UrgentImportOrderNumbersCommand, int>
    {
        [IntentManaged(Mode.Merge)]
        public UrgentImportOrderNumbersCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<int> Handle(UrgentImportOrderNumbersCommand request, CancellationToken cancellationToken)
        {
            if (request.Priority <= 0)
            {
                throw new InvalidOperationException("Priority must be positive.");
            }

            return await base.Handle(request, cancellationToken);
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class UrgentImportOrderNumbersCommandValidator : AbstractValidator<UrgentImportOrderNumbersCommand>
    {
        [IntentManaged(Mode.Merge)]
        public UrgentImportOrderNumbersCommandValidator()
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