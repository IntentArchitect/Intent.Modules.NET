using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.SingleFiles.Application.Common.Interfaces;
using FluentValidation;
using Intent.RoslynWeaver.Attributes;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandModels", Version = "1.0")]

namespace CleanArchitecture.SingleFiles.Application.GenericRequests
{
    public class RetryAuditPingCommand : RetryCommand<AuditPingCommand>, IRequest, ICommand
    {
        public RetryAuditPingCommand(AuditPingCommand command, int attempts) : base(command, attempts)
        {
        }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class RetryAuditPingCommandHandler : RetryCommandHandler<AuditPingCommand>, IRequestHandler<RetryAuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public RetryAuditPingCommandHandler(ISender sender) : base(sender)
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task Handle(RetryAuditPingCommand request, CancellationToken cancellationToken)
        {
            await base.Handle(request, cancellationToken);
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class RetryAuditPingCommandValidator : AbstractValidator<RetryAuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public RetryAuditPingCommandValidator()
        {
            Include(new RetryCommandValidator<AuditPingCommand>());
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            // Implement custom validation logic here if required
        }
    }
}