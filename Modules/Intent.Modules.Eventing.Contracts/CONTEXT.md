# CONTEXT.md — Intent.Eventing.Contracts

Durable architectural decisions and gotchas for the Eventing Contracts module.

## 🏗️ Subscribers get their own copy of a Domain Data Contract (6.2.0)

From Intent.Modelers.Eventing 6.2.0, a message `Property` and an `Eventing DTO-Field` can be typed with a Domain
`Data Contract` (through the `[Data Transfer Type]` trait). Every application already generates its own copy of the
messages, Eventing DTOs and enums it touches; `IntegrationEventDataContract` does the same for Data Contracts.

This exists to model existing (brownfield) systems whose messages already carry a Domain type, not as a pattern for
new designs (user decision 2026-12-01): Intent.Modelers.Eventing's AI rules steer modelling agents to Eventing DTOs.
The copy keeps code apart, but a change to the publisher's Data Contract still changes the message on the wire.

- **Same rule as `IntegrationEventEnum`.** The copy covers Data Contracts reached from subscribed, published and
  associated events and commands: directly, through Eventing DTOs (base and fields), through a contract's base contract
  and through contract-typed attributes. It removes every Data Contract in this application's own Domain designer, so
  the publisher uses the real Domain type through `TemplateRoles.Domain.DataContract`. Only the Domain exclusion is
  copied: the enum registration's commented-out Services exclusion is a known quirk, not a rule to follow.
- **The enum copy walks copied contracts too** (`DataContractCopyModels.GetEnumModelsOfDataContractsToCopy`), so a
  subscriber also gets the enums a copied contract uses.
- **Type-source order:** the message, command and Eventing DTO templates register `IntegrationEventDataContract` before
  `Domain.DataContract`, the way `IntegrationEventEnum` precedes `Domain.Enum`. The copy template itself does the same,
  so a copied contract's attribute typed with a contract this application's own Domain designer holds (e.g. through a
  shared Domain package, and therefore not copied) resolves to that Domain type.
- **Shared blind spots with the enum and Eventing DTO copies, not fixed here:** generic type arguments
  (`PagedResult<Address>`) aren't walked, and every copy writes to `IntegrationEvents/` under this template's
  namespace, so two publishers' same-named contracts would collide, as two publishers' same-named enums already do.
- **Shape and location.** A class with public properties and a static `Create`, like `IntegrationEventDto`, not the
  Domain record with its constructor, so serializers treat it like the other eventing types. It uses the template's own
  namespace and folder, like the enum copy. Rejected: the `IntegrationEventDto` package-plus-folder namespace, which
  would put a subscriber's copy under the publisher's Domain package name.
- **No Intent.Modelers.Domain dependency.** The template's model is the contract's `IElement` (Module Builder
  `Custom Type`), and `DataContractCopyModels` identifies a contract, its attributes and its base by specialization
  (ids copied from Intent.Modelers.Domain's `DataContractModel` / `AttributeModel`, and the `Data Contract
  Generalization` association). Rejected: putting the collectors in Intent.Modelers.Eventing or .EventInteractions,
  which would make those designer modules depend on Intent.Modelers.Domain.
- **The copy's static `Create` takes only the contract's own attributes**, not inherited ones (e.g. a base
  `ContactPoint.Label`), exactly like `IntegrationEventDto.Create` with a base DTO. The properties are still public and
  settable, so code that needs the base value sets it with an object initializer. Kept consistent with the DTO copy
  rather than diverging for one template.
- **Value Objects are not copied.** A copied contract with a Value Object attribute raises an `ElementException` on
  the message property that reached it, suggesting an Eventing DTO. Copying Value Objects would be a second feature, and
  the case is rare in messages. A publisher's own contracts are exempt, since nothing is copied.
- **A subscriber needs only the publisher's Eventing package (verified 2026-11-29).** In a two-application test
  (`D:\Source\Scratchpad\ContractTest`, Publisher and Subscriber on ASP.NET Core Clean Architecture with MassTransit),
  the Subscriber referenced only `Publisher.Eventing.Messages`. Its Software Factory still read the publisher's Domain
  package through that package's own reference and generated `Address`, its base `ContactPoint` and the `AddressType`
  enum the contract uses; both solutions built with 0 errors. The same holds for Domain enums on messages. The
  subscriber's Services *designer*, however, shows such a property's type as not found (no validation error), because
  the designer only resolves packages the subscriber references directly. Generation is unaffected.
- **The enum copy and the Data Contract copy land in different folders.** `IntegrationEventEnum`'s `EnumModel` carries
  its Domain folder (`IntegrationEvents/Contracts/AddressType.cs`), while the `IElement`-based Data Contract copy has no
  folder (`IntegrationEvents/Address.cs`). Both compile; the copy resolves the enum through its `using`.

## 🏗️ Domain-interaction mapping in processing handlers is deliberately self-contained

Integration/Domain Event Handlers can host Domain Interactions (Query, Create Entity, etc.) via
`ApplicationServiceInteractionInstaller` (`FactoryExtensions/`), which calls the SDK's
`method.ImplementInteractions(...)`. Crucially, this module does **not** depend on
`Intent.Application.DomainInteractions`. The interaction *framework* (`ImplementInteractions`,
`IInteractionStrategy`, `IMappingTypeResolver`, the mapping engine) lives in the SDK
(`Intent.Modules.Common.CSharp`), and this module supplies its **own** mapping resolvers under
`MappingTypeResolvers/` (`ProcessingHandlerDomainMappingTypeResolver`,
`ProcessingHandlerDomainUpdateMappingTypeResolver`, `MessageCreationMappingTypeResolver`) rather than
reusing the resolvers from `Intent.Application.DomainInteractions`.

**Rule:** keep it that way. Do not add a dependency on `Intent.Application.DomainInteractions` just to
borrow a resolver (e.g. `EntityCreationMappingTypeResolver`) — that would couple every eventing consumer
to the domain-interactions module. If a processing-handler resolver is missing a case that the
DomainInteractions equivalent handles, **port the specific branch** into the local resolver instead.

## ⚠️ Local resolvers must mirror the DomainInteractions equivalents' node-matching (v6.1.3)

Because the resolvers here are hand-maintained copies of a subset of DomainInteractions' logic, they can
drift. `ProcessingHandlerDomainMappingTypeResolver` originally claimed only `model.IsClassModel() ||
model.IsConstructorModel()` for object-initialisation. That misses a **collection-typed node whose element
type is a Class** — e.g. a Create Entity Mapping child like `CatalogueItems` projecting a query result's
collection onto `ICollection<CatalogueItem>`. `IsClassModel()` is true only when the node's *own* model is
a class (the root entity), not when the node's *type reference* element is a class. The missed node fell
through to the default resolver and was emitted as a bare assignment
(`CatalogueItems = dto.CatalogueItems`) instead of a `Select(...).ToList()` projection — which does not
compile (CS0266). The fix added `|| model.TypeReference?.Element?.SpecializationType == "Class"`, mirroring
the branch that `Intent.Application.DomainInteractions`'s `EntityCreationMappingTypeResolver` already had.
`ObjectInitializationMapping` detects the collection and emits the projection.

Regression coverage: `Tests\Subscribe.MassTransit.DomainInteractionsRepro` — a MassTransit Integration
Event Handler with `[call] result = GetCatalogueByIdQuery(...)` then `[create] catalogue: Catalogue`,
where `CatalogueItems` is sourced through `result`. Re-run Software Factory there after any change to the
`MappingTypeResolvers/` and confirm the projection still generates.
