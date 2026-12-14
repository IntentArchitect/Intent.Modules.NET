using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.Common.Interfaces;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.Batch
{
    public class BatchCommand<T> : ICommand
    {
        public BatchCommand(List<T> items)
        {
            Items = items;
        }

        public List<T> Items { get; set; }
    }
}