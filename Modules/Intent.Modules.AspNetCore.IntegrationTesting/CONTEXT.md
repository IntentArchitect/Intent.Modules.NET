# CONTEXT — Intent.Modules.AspNetCore.IntegrationTesting

## Why this module generates its own DTOs/Commands/Queries/Enums instead of referencing the Application layer

The generated `*.IntegrationTests` project does **not** reuse the real Command/Query/DTO/Enum
types from the Application project, even though it has a direct `ProjectReference` to the
generated Api project (and therefore transitively to Application/Domain) and hosts the API
in-process via `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory`). Instead, the
`DtoContract`, `EnumContract`, `ProxyServiceContract`, etc. templates in this module
independently regenerate equivalent types inside the test project, then call the API through a
generated proxy.

**This is not a hard architectural requirement — it's inherited implementation reuse.**

Origin: commit `22f0ab8970` ("Wip Integration Tests module", Jan 2024) created this module by
generalizing the *existing* HTTP-client proxy-generation pipeline
(`Intent.Modules.Contracts.Clients.Shared` / `Intent.Modules.Integration.HttpClients.Shared`)
that was originally built for **genuinely external consumers** — Blazor WASM frontends, Dapr
service invocation, cross-service HTTP clients — where no assembly reference to the API is
possible. The same commit bumped release notes across `Intent.Modules.Blazor.HttpClients`,
`Intent.Modules.Dapr.AspNetCore.ServiceInvocation`, and `Intent.Modules.Integration.HttpClients`
with the identical line: *"Improvement: Underlying proxy templates updated to support alternate
Metadata models."* — i.e. the shared base was generalized to also accept CQRS
Commands/Queries/Services as its model source, and this module was plugged into it, rather than
a new "pull types straight from Application" code path being written.

**Why this still has value even though the project reference exists today:**
- Forces a genuine serialize → HTTP pipeline → deserialize round-trip using independently
  generated types, decoupling the test project's compile-time surface from internal
  Application-layer renames/restructuring that don't change the wire shape.
- Keeps the generation strategy uniform with the case where these tests *are* pointed at a
  separately deployed instance with no project reference at all (this module pulls in
  `Testcontainers.PostgreSql`, suggesting that fuller/remote test topologies are an intended
  future direction, even though the current scaffold always uses in-process `WebApplicationFactory`).

**Cost of this choice:** any defect in the shared base template propagates here. See below.

## Known shared-base defect affecting generated DTOs

`DtoContractTemplateBase` (owned by `Intent.Modules.Contracts.Clients.Shared`, not this module)
only ever emits a **parameterless** constructor that null!-initializes non-nullable reference
members:

```csharp
// Modules/Intent.Modules.Contracts.Clients.Shared/Templates/DtoContract/DtoContractTemplateBase.cs
// lines ~85-91
if (nullableMembers.Any())
{
    @class.AddConstructor(ctor =>
    {
        ctor.AddStatements(nullableMembers); // no parameters ever added
    });
}
```

A `ConstructorParameters()` helper exists in the same file (~lines 195-207) but is **never
called** from the constructor-generation path. Result: if the corresponding application-layer
DTO has a parameterized/required constructor, the test-project copy generated here only gets a
parameterless one (e.g. `BrandDto()`, `CountryDto()` in generated test output) — which is the
"invalid constructor" symptom reported against this module. The bug lives in the shared base,
not in this module's templates, so fixing it here means either patching the shared base or
adding a factory-extension-level workaround in this module — confirm which before touching
`DtoContractTemplateBase` directly, since `Intent.Modules.Contracts.Clients.Shared` is consumed
by other modules too (see below).

## Why the SQLite fixture passes a connection object, not a connection string

`EFContainerFixture` serves every EF-backed provider, but SQLite is the only one that is not
container-backed — it runs in-process. `DbStrategy` was therefore generalised away from
container-only vocabulary into two factories: `ForContainer` (a Testcontainers container, started
and stopped via `StartAsync`/`StopAsync`, connection supplied as `_dbContainer.GetConnectionString()`)
and `ForConnection` (a live `DbConnection`, opened and disposed, supplied as the field itself).

Anything that only resolves against the `Testcontainers` package must be emitted from the container
side of that split, never from the shared body of the template. `DotNet.Testcontainers.Builders` and
`DotNet.Testcontainers.Configurations` were originally added unconditionally; under SQLite there is no
Testcontainers reference for them to bind to, so they now live in `DbStrategy.ContainerUsings` and are
merged in by `ForContainer` only. The same rule applies to any future NuGet package or using.

The SQLite arm uses `Filename=:memory:` and hands EF Core **the open `SqliteConnection` object**
rather than a connection string. This is load-bearing, not stylistic: an in-memory SQLite database
exists only while a connection to it is open. Given a connection *string*, EF opens and closes its own
connection per operation, and the database — including the schema just built by
`context.Database.EnsureCreated()` in `ConfigureTestServices` — is destroyed before the first test
runs. The failure surfaces as `SqliteException: no such table`, which reads like a migration problem
rather than a lifetime problem. Do not "simplify" this back to a connection string.

Ordering that makes this safe: xUnit awaits `IntegrationTestWebAppFactory.InitializeAsync()` (which
awaits the fixture's, opening the connection) before any test body calls
`BaseIntegrationTest.CreateClient()`, and `CreateClient()` is what triggers `ConfigureWebHost` →
`ConfigureTestServices` → `EnsureCreated()`. The connection is therefore always open by the time the
schema is created.

Two related consequences worth knowing before changing this area:

- **No NuGet package is declared** for the SQLite arm. `Intent.EntityFrameworkCore` adds
  `Microsoft.EntityFrameworkCore.Sqlite` to the Infrastructure project whenever the provider is
  selected, and it reaches the test project transitively through the project reference. This differs
  deliberately from the Testcontainers arms, where nothing else brings the package in.
- **Schema comes from `EnsureCreated()`, not migrations**, so SQLite runs are blind to anything
  expressed only in a migration. Combined with SQLite's divergence from SQL Server/PostgreSQL on
  `decimal` precision, `DateTimeOffset`, schemas, computed columns and sequences, SQLite is the
  fast/container-free option, not the faithful one. The generated `integration-test` skill states this
  explicitly so agents report provider quirks as findings instead of bending tests around them.

## The Cosmos fixture pins the full emulator image (2.1.2)

`Testcontainers.CosmosDb` 4.16.0 (raised from 4.9.0 in the 2026-11 NuGet bump) changed its default image to
`mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:vnext-preview`, and made the image-less
`CosmosDbBuilder()` obsolete. The fixture relied on the default, and was written for the full emulator: HTTPS with
certificate validation turned off. Against `vnext-preview` every call failed with "The SSL connection could not be
established".

The fixture now passes `mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:latest` to the builder and keeps
HTTPS. Measured on `AdvancedMappingCrud.Cosmos.Tests` (2026-11-30): with that image 44/44 pass. Rejected:
switching the fixture to `http://` for `vnext-preview`. It connected, but `GetOrders` failed inside the emulator
("Unknown JsonNodeType") and `GetBasicOrderBy` (an ORDER BY query) hung until the run was aborted: 8 passed before
that. A hand-written harness had passed 24/24 on `vnext-preview`, but its tests did not exercise those queries, so
it was not evidence for the generated suite.

Also kept from that work: `WithLimitToEndpoint(true)`, so the SDK does not follow the emulator's advertised
endpoints away from the mapped port, and `DisposeAsync` disposing the container. `FixRequestLocationHandler`
stays: the emulator reports 8081 in its account metadata, not the mapped port. Revisit the image when
`vnext-preview` supports the generated queries, or if Microsoft retires the full Linux emulator image.

## Declared dependency on `Intent.Metadata.RDBMS` (2.1.2)

The templates and `ContainerHelper` read `GetDatabaseSettings().DatabaseProvider()` from
`Intent.Modules.Metadata.RDBMS` (a `PackageReference` in the `.csproj`) to choose the fixture. A
`PackageReference` adds no `.imodspec` dependency, so the module installed without it and failed at run time in an
application that had no RDBMS module. The `<dependency id="Intent.Metadata.RDBMS" version="3.5.9" />` is
hand-added (it matches the `.csproj` version); raise both together.

## The `integration-test` skill: trimmed text, no pointer rule (2.1.1)

- **The skill keeps what is specific to this generated project**: test through HTTP only with `CreateClient()`;
  don't use the generated service proxies, and turn off `Generate Service Proxies for Testing` if they break the
  build (a deleted proxy file comes back); keep each class's generated signature and attributes (the classes are
  `Mode.Merge, Signature = Mode.Fully`); the collection's database is shared and never reset, so tag test data and
  never assert counts; arrange through the API; built-in assertions only (FluentAssertions' licence is commercial).
  Removed: generic xUnit and HTTP-testing advice, and internal notes that had leaked into the text. The database
  section is still chosen at generation time (`UsesInProcessDatabase()`): Testcontainers, or in-memory SQLite.
- **Calm description that names the project, no pointer rule.** The description is a "Use when…" sentence naming the
  `*.IntegrationTests` project, which is always the generated test project's name. A glob-scoped rule telling agents
  to load the skill was built and removed before release: in the evaluation (skills inventory report, §17) trimmed
  skills loaded from their names and descriptions alone. The full reasoning is in `Intent.Application.MediatR`'s
  `CONTEXT.md`, "Handler skills: trimmed text, no pointer rule".
- **The test class's AI context names the work, not a handler.** `ServiceEndpointTestTemplate`'s `WithAIContext`
  says to use the skill "when you add or change tests in this class"; the old "when modifying this handler" was
  copied from a handler template.

## Related/affected modules

- `Intent.Modules.Contracts.Clients.Shared` — owns `DtoContractTemplateBase`; this module's
  `DtoContractTemplatePartial`/`DtoContractTemplateRegistration` extend it. Any fix to the
  constructor-generation defect affects every consumer of this base, not just IntegrationTesting.
- `Intent.Modules.Integration.HttpClients.Shared` — sibling consumer of the same
  "alternate metadata model" proxy generalization introduced alongside this module.
- `Intent.Modules.Blazor.HttpClients`, `Intent.Modules.Dapr.AspNetCore.ServiceInvocation` —
  other consumers of the shared proxy/DTO pipeline; same generation lineage, same potential
  exposure to the constructor defect if they hit the same nullable-member + required-constructor
  shape.

## Generation mechanics

- `DtoContractTemplateRegistration.GetModels()` discovers DTOs via
  `_metadataManager.GetServicesAsProxyModels(application)` →
  `RegistrationHelper.GetReferencedDTOModels(p, true)`, not via the standard
  `Application.Contracts.Clients` DTO discovery path.
- Generated test project (`*.IntegrationTests.csproj`) has a real `ProjectReference` to the
  generated Api project and uses `Microsoft.AspNetCore.Mvc.Testing` for an in-process
  `TestServer` — so reusing real Application types is technically possible today; it's a design
  choice inherited from history, not a current technical constraint.
