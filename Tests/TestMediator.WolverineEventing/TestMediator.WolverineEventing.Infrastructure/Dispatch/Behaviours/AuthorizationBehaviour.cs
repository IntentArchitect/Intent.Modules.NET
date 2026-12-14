using System.Reflection;
using Intent.RoslynWeaver.Attributes;
using Mediator;
using TestMediator.WolverineEventing.Application.Common.Exceptions;
using TestMediator.WolverineEventing.Application.Common.Interfaces;
using TestMediator.WolverineEventing.Application.Common.Security;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Application.Mediator.AuthorizationBehaviour", Version = "1.0")]

namespace TestMediator.WolverineEventing.Infrastructure.Dispatch.Behaviours
{
    public class AuthorizationBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : global::Mediator.IMessage
    {
        private readonly ICurrentUserService _currentUserService;

        public AuthorizationBehaviour(ICurrentUserService currentUserService)
        {
            _currentUserService = currentUserService;
        }

        public async ValueTask<TResponse> Handle(
            TRequest message,
            MessageHandlerDelegate<TRequest, TResponse> next,
            CancellationToken cancellationToken)
        {
            var authorizeAttributes = message.GetType().GetCustomAttributes<AuthorizeAttribute>();

            foreach (var authorizeAttribute in authorizeAttributes)
            {
                await EnsureAuthenticatedAsync();
                await EnsureInAnyRoleAsync(authorizeAttribute.Roles);
                await EnsureAnyPolicyAsync(authorizeAttribute.Policy);
            }

            // User is authorized / authorization not required
            return await next(message, cancellationToken);
        }

        private async Task EnsureAuthenticatedAsync()
        {
            // Must be an authenticated user
            if (await _currentUserService.GetAsync() is null)
            {
                throw new UnauthorizedAccessException();
            }
        }

        private async Task EnsureInAnyRoleAsync(string roles)
        {
            // Role-based authorization: must be a member of at least one role in roles
            if (string.IsNullOrWhiteSpace(roles))
            {
                return;
            }

            foreach (var role in roles.Split(",").Select(x => x.Trim()))
            {
                if (await _currentUserService.IsInRoleAsync(role))
                {
                    return;
                }
            }

            throw new ForbiddenAccessException();
        }

        private async Task EnsureAnyPolicyAsync(string policies)
        {
            // Policy-based authorization: must be authorized by at least one policy
            if (string.IsNullOrWhiteSpace(policies))
            {
                return;
            }

            foreach (var policy in policies.Split(",").Select(x => x.Trim()))
            {
                if (await _currentUserService.AuthorizeAsync(policy))
                {
                    return;
                }
            }

            throw new ForbiddenAccessException();
        }
    }
}