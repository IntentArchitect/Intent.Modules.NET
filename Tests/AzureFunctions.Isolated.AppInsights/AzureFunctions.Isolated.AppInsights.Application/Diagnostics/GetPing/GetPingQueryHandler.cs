using System;
using System.Threading;
using System.Threading.Tasks;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.QueryHandler", Version = "1.0")]

namespace AzureFunctions.Isolated.AppInsights.Application.Diagnostics.GetPing
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class GetPingQueryHandler : IRequestHandler<GetPingQuery, string>
    {
        [IntentManaged(Mode.Merge)]
        public GetPingQueryHandler()
        {
        }

        /// <summary>
        /// Minimal HTTP-triggered function used to show that the generated isolated worker host fails at startup (Application Insights package mismatch) before any function is invoked.
        /// </summary>
        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<string> Handle(GetPingQuery request, CancellationToken cancellationToken)
        {
            return await Task.FromResult("pong");
        }
    }
}