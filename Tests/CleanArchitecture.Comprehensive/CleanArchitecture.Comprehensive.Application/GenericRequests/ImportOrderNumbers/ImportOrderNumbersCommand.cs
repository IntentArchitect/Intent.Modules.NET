using System.Collections.Generic;
using CleanArchitecture.Comprehensive.Application.Common.Interfaces;
using CleanArchitecture.Comprehensive.Application.GenericRequests.Batch;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.ImportOrderNumbers
{
    public class ImportOrderNumbersCommand : BatchCommand<int>, IRequest<int>, ICommand
    {
        public ImportOrderNumbersCommand(List<int> items) : base(items)
        {
        }
    }
}