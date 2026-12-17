### Version 1.3.1

- Improvement: Updated NuGet package versions:
  - `WolverineFx` 5.41.0 → 5.41.1
- Improvement: `WolverineFx` is held on the 5.x line, at the same version in every Wolverine module, until Wolverine 6 and 7 are reviewed against the templates.

### Version 1.3.0

- New Feature: Generic Commands and Queries and their closed uses. A generic request generates an open request (keeping the `ICommand` / `IQuery` marker, with no constraints) and an abstract base handler whose `protected` `Handle` Wolverine doesn't discover, which `WolverineConfiguration` leaves out of its `IncludeType<>()` list; a Command or Query inheriting it with type arguments generates a subclass and a handler whose own `Handle` starts as `return await base.Handle(...)` and, like any handler body, is yours to change. Several closed uses can share the same type arguments. Commands and Queries marked abstract generate abstract classes. Inheritance it can't generate yet (a base with no generic types, a partial close, a chain) and invoking a generic request itself show a designer warning, and the handler skills say to invoke a closed use.
- Improvement: Installing `Intent.Application.FluentValidation` now installs `Intent.Application.Wolverine.FluentValidation` 1.2.0 or later, which validates generic requests and their closed uses.

### Version 1.2.2

- Improvement: Command and Query properties and return types typed with a Domain `Data Contract` now generate the Data Contract's type, with a `using` for its namespace, in the request and its handler.

### Version 1.2.1

- Improvement: The `wolverine-command-handler` and `wolverine-query-handler` skills are shorter: repeated sections are gone and each rule is stated once. They keep the rules on scope (change only what the task needs), domain language, following similar handlers, checking existence and permission before a command changes state, and applying the same filters and visibility rules in queries. They also still tell the agent to read the handler, its request and the domain types it touches before writing, and to review its code against every rule before finishing.

### Version 1.2.0

- Improvement: Updated NuGet package versions:
  - `WolverineFx` 5.39.5 → 5.41.0

### Version 1.1.3

- Fixed: The Software Factory failed with "Could not find template from dependency: Intent.Application.FluentValidation.Dtos.ValidatorProviderInterface" in a Wolverine application without `Intent.Application.FluentValidation.Dtos`, for example one without Application Services. `ValidationMiddleware` and its pipeline registration are now generated only when that module is installed.

### Version 1.1.2

- Improvement: Command and Query handler `Handle` methods are now generated with `Body = Mode.Ignore` when `Intent.Application.CQRS.CRUD` is not installed, as nothing can implement them.
- Improvement: Commands and Queries now get a Services designer warning when a property without a default value follows one with a default value, as the generated constructor drops that default. The check previously lived in `Intent.Modelers.Services.CQRS`.

### Version 1.1.1

- Fixed: `ValidationMiddleware.cs` no longer emits an unused `using System.Reflection;` — the reflection calls in the generated file (`GetMethod`/`Invoke`/`MakeGenericMethod`) are reached through `var`-typed values, so the type name was never actually spelled out and the using was dead weight in every consuming application.

### Version 1.1.0

- Breaking Change: this module's own `WolverineConfiguration` class is removed. It now contributes a private `ConfigureCqrs` method (and one call statement) directly into `Intent.Wolverine.Common`'s shared `WolverineConfiguration.Configure(WolverineOptions, IConfiguration)`, alongside `Intent.Eventing.Wolverine`'s `ConfigureEventing` when that module is also installed - one generated configuration class per application instead of one per Wolverine module.
- Fixed `Intent.Wolverine.Common` not being declared as an imodspec dependency, so installing this module now automatically brings it in instead of requiring a separate manual install.
- New Feature: `WolverineConfiguration.Configure` now emits an explicit `opts.Discovery.IncludeType<THandler>()` for every CQRS command and query handler this module generates, so each handler registration is attributable to the module that owns the handler rather than riding in on a blanket assembly scan. The existing `opts.Discovery.IncludeAssembly(typeof(ICommand).Assembly)` is retained deliberately: Wolverine's conventional discovery only scans the entry assembly, so that line is the only thing bringing the Application layer into discovery scope, and sibling modules that generate convention-named handlers there without registering their own types (notably `Intent.Application.Wolverine.DomainEvents`) still depend on it. Registering the same handler type by both routes is idempotent — verified against WolverineFx 5.39.5 that the handler chain holds exactly one call for that type/method.
- Breaking Change: `WolverineRegistrationFactoryExtension` no longer owns the `builder.Host.UseWolverine(...)` registration. It now depends on the new `Intent.Wolverine.Common` module, which seeds that registration, and appends its CQRS configuration statement to it at an explicit factory-extension `Order`. This removes the `lambdaBlock.Statements.Clear()` call that could silently discard another Wolverine module's contribution to the same lambda depending on execution order. This module no longer bundles its own copy of the `Intent.Wolverine.Common` assembly either, so the two can't disagree about which copy the module loader binds to. Generated output is unchanged.
- Removed: the Azure Functions host registration. Wolverine's host registration is now ASP.NET-host-only; it never worked correctly under any `TypeLoadMode` in the Azure Functions isolated worker model, so nothing that previously ran successfully is lost. An application running `Intent.Application.Wolverine` on an Azure Functions host should not upgrade past this version without reviewing that impact.
- Improvement: Added default Template Classification and Priorities.

### Version 1.0.3

- New Feature: Added `MessageBusFlushMiddleware`, which flushes the `Intent.Eventing.*` message bus after a command/query handler succeeds (mirroring MediatR's `MessageBusPublishBehaviour`), so integration events published during a handler are no longer silently dropped when an eventing module is installed alongside Wolverine. Ordered to run after `UnitOfWorkMiddleware` so the flush happens post-commit.
- Improvement: Reworded the `wolverine-command-handler` and `wolverine-query-handler` AI skill descriptions to an imperative "MUST load before..." trigger naming the handler file the agent is about to edit, so coding agents reliably load them instead of skipping them.

### Version 1.0.2

- Fixed: `WolverineRegistrationFactoryExtension` threw `More than one instance of template App.Program was found` in applications with more than one ASP.NET Core host; Wolverine is now registered on every host's `Program` file.
- Improvement: Updated generated code so warnings no longer generated.

### Version 1.0.1

- Improvement: Additional context for the AI around how to implement the handler for a Wolverine handler.

### Version 1.0.0

- New Feature: Initial release of the Wolverine application module.

> ⚠️ NOTE
> 
> When migrating from MediatR's patterns to Wolverine, any updates you made to the Pipeline Behaviours will need to be manually ported to the Middleware pipeline in Wolverine or it will be lost.
