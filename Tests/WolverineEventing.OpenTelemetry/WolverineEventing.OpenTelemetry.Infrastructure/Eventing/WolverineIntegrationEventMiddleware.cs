using System.Transactions;
using Intent.RoslynWeaver.Attributes;
using WolverineEventing.OpenTelemetry.Domain.Common.Interfaces;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Eventing.Wolverine.WolverineIntegrationEventMiddleware", Version = "1.0")]

namespace WolverineEventing.OpenTelemetry.Infrastructure.Eventing
{
    public class WolverineIntegrationEventMiddleware
    {
        private readonly IUnitOfWork _unitOfWork;

        public WolverineIntegrationEventMiddleware(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        public Scope Before()
        {
            return new Scope
            {
                Transaction = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted }, TransactionScopeAsyncFlowOption.Enabled)
            };
        }

        public async Task AfterAsync(Scope scope, CancellationToken cancellationToken)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            scope.Transaction.Complete();
            scope.Committed = true;
        }

        public async Task FinallyAsync(Scope scope, CancellationToken cancellationToken)
        {
            scope.Transaction.Dispose();
        }

        public sealed class Scope
        {
            public TransactionScope Transaction { get; set; }
            public bool Committed { get; set; }
        }
    }
}