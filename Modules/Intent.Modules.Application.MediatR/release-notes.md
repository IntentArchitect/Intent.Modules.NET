### Version 4.8.0

- New Feature: Generic Commands and Queries and their closed uses. A generic request generates an open request and an abstract base handler, constrained by convention (`where T : IRequest<R>`) and carrying no MediatR interface; a Command or Query inheriting it with type arguments generates a MediatR request and a handler whose `Handle` starts as `return await base.Handle(...)` and, like any handler body, is yours to change. Several closed uses can share the same type arguments. Commands and Queries marked abstract generate abstract classes. Inheritance it can't generate yet (a base with no generic types, a partial close, a chain) and invoking a generic request itself show a designer warning, and the handler skills say to invoke a closed use.
- Improvement: Installing alongside `Intent.Application.MediatR.FluentValidation` now requires 4.14.0 or later, which validates generic requests and their closed uses.

### Version 4.7.8

- Improvement: Command and Query properties and return types typed with a Domain `Data Contract` now generate the Data Contract's type, with a `using` for its namespace, in the request and its handler.

### Version 4.7.7

- Improvement: The `mediatr-command-handler` and `mediatr-query-handler` skills are shorter: repeated sections are gone and each rule is stated once. They keep the rules on scope (change only what the task needs), domain language, following similar handlers, checking existence and permission before a command changes state, and applying the same filters and visibility rules in queries. They also still tell the agent to read the handler, its request and the domain types it touches before writing, and to review its code against every rule before finishing.
- Fixed: The module declared `Intent.Common` 3.11.0 but uses its Markdown file builder, which needs 3.11.1, so installing it beside `Intent.Common` 3.11.0 could fail at run time; the dependency is now 3.11.1.

### Version 4.7.6

- Improvement: Command and Query handler `Handle` methods are now generated with `Body = Mode.Ignore` when neither `Intent.Application.MediatR.CRUD` nor `Intent.Application.CQRS.CRUD` is installed, as nothing can implement them.
- Improvement: Commands and Queries now get a Services designer warning when a property without a default value follows one with a default value, as the generated constructor drops that default. The check previously lived in `Intent.Modelers.Services.CQRS`.

### Version 4.7.5

- Improvement: Added default Template Classification and Priorities.

### Version 4.7.4

- Improvement: Reworded the `mediatr-command-handler` and `mediatr-query-handler` AI skill descriptions to an imperative "MUST load before..." trigger naming the handler file the agent is about to edit, so coding agents reliably load them instead of skipping them.

### Version 4.7.3

- Improvement: Scoped the `CommandHandlerSkillTemplate` / `QueryHandlerSkillTemplate` AI skill files to the new `AI.Context.Skills.Handler` role so EF Core, EF Repositories, and AutoMapper handler-specific guidance (SaveChanges rules, repository Update rules, mapper verification gates) is generated onto them, matching the same guidance already generated for other CQRS transports (e.g. Wolverine).
- Improvement: Tweaked Command and Query Handler skill descriptions.

### Version 4.7.2

- Fixed: Small fix in the template-id of the generated skill file for the QueryHandlerSkill

### Version 4.7.1

- Improvement: Tweaked CommandHandler skill around automatic Unit Of Work.

### Version 4.7.0

- Improvement: AI Context supplied for supplying context and skills.
- Improvement: Format Command/Query default values to valid C# code for a given type.

### Version 4.6.2

- Improvement: Generate `[DefaultValue(...)]` attributes for Command/Query DTO fields with default values.

### Version 4.6.1

- Improvement: Improved handling of collection default values on constructors

### Version 4.6.0

- Improvement: Module dependencies updated.
- Fixed: `CommandQueryMappingResolver` is now internal and allocated to a namespace to prevent it from being confused with the one in `Intent.Application.DomainInteractions`.

### Version 4.5.4

- Fixed: SendOnMediatorInteractionStrategy didn't match on how many mappings were available causing an exception with unclear message.

### Version 4.5.3

- Improvement: XML Documentation improvements for Command and Query models.
- Fixed: Performing an "invocation" on a CQRS Command with a return type will now detect if it has a return value. This helps to auto-return when return types match.

### Version 4.5.2

- Improvement: Updated projectUrl to reference external documentation instead of local README.

### Version 4.5.1

- Improvement: Detects existence and name of `CancellationToken` parameter before adding to the `Send` invocation.

### Version 4.5.0

- Improvement: Select whether to lock the version of the MediatR Nuget package to the one prior to the commercial version or proceed to use the commercial version accepting its license. Read the article [here](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/).

> ⚠️ NOTE
>
> If you decide to go with the commercial version you will need to obtain and specify the license key.
> This can be done by requesting one as indicated in the article above and then inserting it into the `appsettings.json` under `MediatR:LicenseKey` (or as an environment variable `MediatR__LicenseKey`).

### Version 4.4.2

- Improvement: `Query` not represent `QueryModels`.

### Version 4.4.1

- Improvement: Locked MediatR NuGet package version
- Improvement: Handlers with no auto-implementation will now generate with an `IntentManaged` Body mode of Merge and their `throw new NotImplemented()` statements have been commented with [IntentInitialGen to prevent them from returning when deleted](https://docs.intentarchitect.com/articles/application-development/code-management/code-management-csharp/code-management-csharp.html#the--intentinitialgen-instruction). (Note: A side effect of this improvement is that entries may appear in the Customizations tab of the Software Factory or existing entries may no longer be approved and they will need to reviewed).

### Version 4.4.0

- Improvement: Provides a `_mediator.Send(...)` implmentation strategy for the new interactions system.

### Version 4.3.4

- Improvement: Default values on Query properties will now be output.

### Version 4.3.3

- Improvement: Updated NuGet package versions.

### Version 4.3.2

- Improvement: `Roles` and `Policies` will now used constants instead of strings, if they are available.

### Version 4.3.1

- Improvement: Included module help topic.

### Version 4.3.0

- Improvement: The `Authorize` stereotype has been removed and its usage has been replaced with the `Security` stereotype. A module migration will automatically convert existing `Authorize` stereotypes to `Secured` stereotypes which should allow everything to continue working without any additional intervention required.

  > ⚠️ **NOTE**
  >
  > A consequence of this change is that `Security` stereotype will now also cause `[Authorization]` to be added to generated `Command` and `Query` classes. If prior to upgrading this module you had only `Security` stereotypes applied to `Command` and `Query` element types, generated classes from them will now have `[Authorize]` attributes added to them.

- Improvement: The `Security` Stereotype can now be applied multiple times to an element to represent an `AND` security requirement.
- Improvement: An `OpenAPI Settings` Stereotype can now be applied to the types `DTO Field` and `Parameter`, allowing for example values to be set to reflect in the OpenApi spec.
- Improvement: Updated NuGet package versions.

### Version 4.2.10

- Improvement: `IQuery` and `ICommand` using CSharpFileBuilder paradigm.

### Version 4.2.9

- Improvement: Default values on Command properties are now used in the Command constructor, provided there are no properties which proceed it without a default value.

### Version 4.2.8

- Improvement: Updated module NuGet packages infrastructure.

### Version 4.2.7

- Improvement: Updated NuGet packages to latest stables.

### Version 4.2.6

- Improvement: Improved `Authorized` modeling.

### Version 4.2.5

- Improvement: Added `TODO` comments on `NotImplementedException`.

### Version 4.2.4

- Improvement: Application Client Dto type using directives also to be resolved now in Command/Query handlers.

### Version 4.2.3

- Improvement: Updated Interoperable dependency versions.

### Version 4.2.2

- Improvement: Upgraded module to support new 4.1 SDK features.

### Version 4.2.0

- Improvement: Added Support for `+` in roles, to describe `and` relationships between roles e.g. `Admin,Manager` (or) vs `Admin+Manager` (and)

### Version 4.1.7

- Fixed: `QueryHander` and `CommandHandler` where incorrectly using `WithBaseType` instead of `InmplementsInterface` for `IRequestHandler`.

### Version 4.1.4

- Improvement: Introduced new "Consolidate Command/Query associated files into single file" setting. When enabled, commands/queries are no longer generated into sub-folders and their respective handlers and validators (as applicable) are now embedded within them as opposed to being generated separately. See the [README](https://github.com/IntentArchitect/Intent.Modules.NET/blob/development/Modules/Intent.Modules.Application.MediatR/README.md#cqrs-settings) for more details.
- Improvement: Internal model update for better identifying Command / Query Templates during Software Factory Execution.

### Version 4.1.3

- Fixed: For collections of a non-DTO return types, the handler's would incorrectly generate to return `IEnumerable<T>` instead of `List<T>` in alignment with the generic type argument of their respective `Query`s and `Command`s.

### Version 4.1.0

- Upgrade - Breaking Changes: Upgrades MediatR package to 12.1.1, updated patterns accordingly.

NB there are breaking changes in MediatR 12.1.1, if you have custom `IPipelineBehavior`s you will need to update these, of particular importance is the change to the generic constraints
i.e. `where TRequest : IRequest<TResponse>` changes to `where TRequest : notnull`

### Version 4.0.10

- Fixed: Namespaces would not be added for enums used on `QueryHandler`s and `CommandHandler`s.

### Version 4.0.9

- Fixed: DTOs will now be properly referenced with using directives for Command / Query models.

### Version 4.0.8

- Fixed: Namespaces would not be added for enums used on `Query`s and `Command`s.

### Version 4.0.7

- Update: `Command ModelTemplate` and `QueryModelTemplate` upgraded to CSharpFileBuilder.
- Version bump for dependencies.

### Version 4.0.5

- Update: NuGet dependency on MediatR.Contracts
- Update: Changed default `IntentManged` on `ServiceCallHandler` template to be Merge.

### Version 4.0.4

- Update: Included Service Designer comments on `Query`s and `Command`s as documentation on `Query`s, `Command`s and `CommandHandlers` .

### Version 4.0.2

- Update: Updated Module interoperability for integrating with AspNetCore.

### Version 4.0.0

- New: Upgraded Templates to use new Builder Pattern paradigm.
