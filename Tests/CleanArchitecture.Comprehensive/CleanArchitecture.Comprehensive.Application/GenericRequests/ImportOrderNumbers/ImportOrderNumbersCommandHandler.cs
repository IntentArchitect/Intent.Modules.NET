using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Batch;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandHandler", Version = "2.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.ImportOrderNumbers
{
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
}