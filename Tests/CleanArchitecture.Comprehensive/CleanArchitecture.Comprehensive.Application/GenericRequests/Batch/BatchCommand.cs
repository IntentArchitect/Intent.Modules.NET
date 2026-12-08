using System.Collections.Generic;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.Comprehensive.Application.GenericRequests.Batch
{
    public class BatchCommand<T>
    {
        public BatchCommand(List<T> items)
        {
            Items = items;
        }

        public List<T> Items { get; set; }
    }
}