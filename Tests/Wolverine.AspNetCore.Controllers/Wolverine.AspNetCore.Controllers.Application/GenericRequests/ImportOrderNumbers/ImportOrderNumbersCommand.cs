using Intent.RoslynWeaver.Attributes;
using Wolverine.AspNetCore.Controllers.Application.GenericRequests.Batch;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Wolverine.CommandModels", Version = "1.0")]

namespace Wolverine.AspNetCore.Controllers.Application.GenericRequests.ImportOrderNumbers
{
    public class ImportOrderNumbersCommand : BatchCommand<int>
    {
        public ImportOrderNumbersCommand(List<int> items) : base(items)
        {
        }
    }
}