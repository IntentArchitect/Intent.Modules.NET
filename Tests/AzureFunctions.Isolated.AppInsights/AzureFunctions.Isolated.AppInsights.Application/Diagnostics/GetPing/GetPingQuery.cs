using AzureFunctions.Isolated.AppInsights.Application.Common.Interfaces;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryModels", Version = "1.0")]

namespace AzureFunctions.Isolated.AppInsights.Application.Diagnostics.GetPing
{
    /// <summary>
    /// Minimal HTTP-triggered function used to show that the generated isolated worker host fails at startup (Application Insights package mismatch) before any function is invoked.
    /// </summary>
    public class GetPingQuery : IRequest<string>, IQuery
    {
        public GetPingQuery()
        {
        }
    }
}