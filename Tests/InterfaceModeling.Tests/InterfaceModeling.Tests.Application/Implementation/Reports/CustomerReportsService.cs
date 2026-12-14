using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Application.Interfaces.Reports;
using InterfaceModeling.Tests.Application.Reports;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.ServiceImplementations.ServiceImplementation", Version = "1.0")]

namespace InterfaceModeling.Tests.Application.Implementation.Reports
{
    [IntentManaged(Mode.Merge)]
    public class CustomerReportsService : ICustomerReportsService, IReportSource
    {
        [IntentManaged(Mode.Merge)]
        public CustomerReportsService()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public List<string> GetReportNames(string prefix)
        {
            return [$"{prefix}{GetReportName()}"];
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public string GetReportName()
        {
            return "Customer report";
        }
    }
}