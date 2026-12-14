using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Application.Common.Eventing;
using InterfaceModeling.Tests.Application.Common.Interfaces;
using InterfaceModeling.Tests.Domain.Customers;
using InterfaceModeling.Tests.Domain.Repositories.Customers;
using InterfaceModeling.Tests.Eventing.Messages;
using MediatR;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.MediatR.CommandHandler", Version = "2.0")]

namespace InterfaceModeling.Tests.Application.Customers.CreateCustomer
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, Guid>
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly ICurrentUserService _currentUserService;
        private readonly IMessageBus _messageBus;

        [IntentManaged(Mode.Merge)]
        public CreateCustomerCommandHandler(
            ICustomerRepository customerRepository,
            ICurrentUserService currentUserService,
            IMessageBus messageBus)
        {
            _customerRepository = customerRepository;
            _currentUserService = currentUserService;
            _messageBus = messageBus;
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public async Task<Guid> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
        {
            var currentUser = await _currentUserService.GetAsync();
            var customer = new Customer
            {
                Name = request.Name,
                Email = request.Email,
                TenantId = "default",
                CreatedBy = currentUser?.Name ?? "anonymous",
                CreatedDate = DateTime.UtcNow
            };

            _customerRepository.Add(customer);
            // The new Id is returned and published, so commit before reading it.
            await _customerRepository.UnitOfWork.SaveChangesAsync(cancellationToken);

            _messageBus.Publish(new CustomerCreatedEvent
            {
                CustomerId = customer.Id,
                Name = customer.Name,
                Email = customer.Email,
                Summary = CustomerSummaryDto.Create(customer.Name, customer.Id)
            });

            return customer.Id;
        }
    }
}
