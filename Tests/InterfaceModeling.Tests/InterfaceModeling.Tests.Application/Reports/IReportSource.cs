using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Types.Net.ApplicationInterface", Version = "1.0")]

namespace InterfaceModeling.Tests.Application.Reports
{
    public interface IReportSource
    {
        string GetReportName();
        List<string> GetReportNames(string prefix);
    }
}