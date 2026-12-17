### Version 1.1.1

- Improvement: Updated NuGet package versions:
  - `FluentValidation` 12.1.1 → 12.2.0

### Version 1.1.0

- New Feature: Generic Commands and Queries get a generic validator with the request's generic parameters and constraints, and a closed use's validator includes it, closed over the use's type arguments, so the base request's rules run when the closed use is sent. Requires `Intent.Application.Mediator` 1.2.0.

### Version 1.0.2

- Fixed: `ValidationBehaviour` did not compile in projects with `ImplicitUsings` turned off, because it was missing `using System.Linq;`. Its `Handle` parameter is now named `message`, as in Mediator's `IPipelineBehavior` (SonarAnalyzer S927).

### Version 1.0.1

- Fixed: Command and query validators with nested DTO properties no longer generate a redundant null-forgiving operator (`!`) on `GetValidator<T>()` that SonarAnalyzer rule S8969 reports, which failed builds with warnings treated as errors.

### Version 1.0.0

- New Feature: Initial release. FluentValidation for Mediator: every command and query is validated before its handler runs, with rules your AI agent writes from your domain.
