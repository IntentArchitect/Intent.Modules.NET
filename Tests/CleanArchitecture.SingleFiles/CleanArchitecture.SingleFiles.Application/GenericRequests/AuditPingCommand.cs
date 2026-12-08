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
    public class AuditPingCommand : IRequest, ICommand
    {
        public AuditPingCommand(string note)
        {
            Note = note;
        }

        public string Note { get; set; }
    }

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class AuditPingCommandHandler : IRequestHandler<AuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public AuditPingCommandHandler()
        {
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task Handle(AuditPingCommand request, CancellationToken cancellationToken)
        {
            // Test fixture: the void inner command a RetryCommand<AuditPingCommand> wraps
        }
    }

    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class AuditPingCommandValidator : AbstractValidator<AuditPingCommand>
    {
        [IntentManaged(Mode.Merge)]
        public AuditPingCommandValidator()
        {
            ConfigureValidationRules();
        }

        [IntentManaged(Mode.Merge)]
        private void ConfigureValidationRules()
        {
            RuleFor(v => v.Note)
                .NotNull();
        }
    }
}