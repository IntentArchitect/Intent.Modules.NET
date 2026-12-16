### Version 4.7.9

- Fixed: Raised the `Intent.Application.Contracts` dependency from 5.1.3 to 5.1.7

### Version 4.7.8

- Fixed: A Service Operation parameter or return type set to a Domain `Data Contract` (allowed since `Intent.Modelers.Services` 4.0.17) generated only the bare type name in the service implementation, without a `using`, so it didn't compile.

### Version 4.7.7

- Improvement: The `application-service-implementation` skill is shorter: repeated sections are gone and each rule is stated once. It keeps the rules on scope (change only what the task needs), domain language, following similar services, checking existence and permission before changing state, and applying the same filters and visibility rules in reads. It also still tells the agent to read the service, its interface, DTOs and the domain types it touches before writing, and to review its code against every rule before finishing. Its description names the files it covers (`*Service.cs` under `Implementation`).

### Version 4.7.6

- Improvement: Service operation methods are now generated with `Body = Mode.Ignore` when `Intent.Application.ServiceImplementations.Conventions.CRUD` is not installed, as nothing can implement them.

### Version 4.7.5

- Improvement: Added default Template Classification and Priorities.

### Version 4.7.4

- Improvement: Reworded the `application-service-implementation` AI skill description to an imperative "MUST load before..." trigger naming the file the agent is about to edit, so coding agents reliably load it instead of skipping it.

### Version 4.7.3

- Improvement: Scoped the `ServiceImplementationSkillTemplate` AI skill file to the new `AI.Context.Skills.Handler` role so EF Core, EF Repositories, and AutoMapper handler-specific guidance (SaveChanges rules, repository Update rules, mapper verification gates) is generated onto it, matching the same guidance already generated for other CQRS transports (e.g. Wolverine).

### Version 4.7.2

- Fixed: Mismatch on skill name and usage `traditional-service-implementation` -> `application-service-implementation` fixed to be `application-service-implementation`.

### Version 4.7.1

- Improvement: AI Context supplied for supplying context and skills.

### Version 4.6.1

- Improvement: Prevent `CancellationToken` automatically applied with `Asyncronous` stereotype applied with `No Cancellation Token` set to true.

### Version 4.6.0

- Improvement: Updated dependency modules.

### Version 4.5.14

- Improvement: Documentation and ProjectUrl link added.

### Version 4.5.13

- Improvement: Handlers with no auto-implementation will now generate with an `IntentManaged` Body mode of Merge and their `throw new NotImplemented()` statements have been commented with [IntentInitialGen to prevent them from returning when deleted](https://docs.intentarchitect.com/articles/application-development/code-management/code-management-csharp/code-management-csharp.html#the--intentinitialgen-instruction). (Note: A side effect of this improvement is that entries may appear in the Customizations tab of the Software Factory or existing entries may no longer be approved and they will need to reviewed).

### Version 4.5.12

- Improvement: Updated referenced packages versions

### Version 4.5.11

- Improvement: Added stereotype descriptions in preperation for Intent Architect 4.5. 

### Version 4.5.10

- Improvement: Added support for `Domain` and `Services` naming conventions for `Entities`, `Attributes` and `Operations`.

### Version 4.5.9

- Improvement: Updated module icon

### Version 4.5.8

- Improvement: Removed unnecessary implementation of IDisposable 

### Version 4.5.7

- Improvement: Updated module NuGet packages infrastructure.

### Version 4.5.6

- Improvement: Added `TODO` comments on `NotImplementedException`.

### Version 4.5.5

- Fixed: Due to the nature of how GetTypeName resolves namespaces there are cases where ambiguous references still exist and causes compilation errors, this fix forces to re-evaluate a lot of types in this module.

### Version 4.5.4

- Improvement: Application Client Dto type using directives also to be resolved now in Service implementations.

### Version 4.5.3

- Fixed: Service Operations didn't generate generic type parameters.
- Fixed: Referencing Domain Enums will now add their respective using directives.

### Version 4.5.2

- Fixed: Enums using directives will now be resolved.

### Version 4.5.1

- Improvement: Upgraded module to support new 4.1 SDK features.

### Version 4.4.0

- Update: Constructors will now be "Merge" by default. This will make user based injections and code-gen injections feasible.

### Version 4.3.1

- New: Support for XmlDocComments on Operation Parameters.

### Version 4.2.2

- Feature: It is now possible to specify that only contracts should be generated for a service by applying the `Contract Only` Stereotype to a Service. When applied, the interface ("contract") for the service will still be generated, but no implementation and corresponding dependency injection registration.

### Version 4.2.1

- Asynchronous operations now have `CancellationToken cancellationToken = default` parameter.

### Version 4.2.0

- New: Comments on `Service`s and `Operation`s are added as XmlCodeDocs to generated classes.

### Version 4.1.4

- Updated dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 4.1.0

- New: Implemented using the `CSharpFile` builder pattern.
