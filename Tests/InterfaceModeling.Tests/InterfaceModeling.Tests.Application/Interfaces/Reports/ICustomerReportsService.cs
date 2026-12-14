using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Contracts.ServiceContract", Version = "1.0")]

namespace InterfaceModeling.Tests.Application.Interfaces.Reports
{
    public interface ICustomerReportsService
    {
        List<string> GetReportNames(string prefix);
        string GetReportName();
    }
}