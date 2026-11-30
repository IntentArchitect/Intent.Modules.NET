# Context: Intent.Common.UnitOfWork

## Purpose
Holds the Unit of Work settings and `PersistenceUnitOfWork` (`Shared/PersistenceUnitOfWork.cs`), the shared
generator that wraps a dispatch (a MediatR/Mediator behaviour, a controller action, a message consumer, …) in
the unit of work of every persistence provider installed: EF Core, Cosmos DB, DynamoDB, Dapr state, MongoDB,
Table Storage, Redis OM, and the distributed cache's `IDistributedCacheWithUnitOfWork`. About 18 modules
reference this project and call `ApplyUnitOfWorkImplementations`.

`Intent.Modules.UnitOfWork.Persistence.Shared` is an older shared-project copy of the same generator. Only
`Intent.Aws.Lambda.Functions.Dispatch.Services` uses it; the other modules that import the `.projitems` do
not call it. A change to the chain logic has to be made in both copies.

## Invariants & Constraints
- **The first provider added to the chain is the outermost, so it saves last.** Each link is pushed onto a
  `Stack<ChainOfResponsibility>`; `ExecuteChainOfResponsibilities` pops them so the first one pushed wraps
  all the others, and each link emits its own save after calling `next`.
- **The distributed cache is always the first link (outermost).** Its `SaveChangesAsync()` writes the queued
  cache changes and must run only after every data store has saved. Up to 1.0.5 it was added just before EF,
  so it flushed after the EF commit but before Cosmos, Mongo, Dapr and the other stores saved; a failing
  store save then left the cache holding data that was never persisted.
- **The provider call order is the generated constructor's parameter order, so it never changes.** Each
  `Add…ToChain` also adds its constructor parameter. `BuildChain` therefore calls the providers in their
  original order (the cache just before EF) and puts the cache's link on its own stack, which is placed
  beneath the data stores. Moving the cache's call first instead would reorder the constructor of every
  generated behaviour, controller and consumer that uses the cache. Dependency injection would not care, but
  hand-written positional calls would break, and a constructor a consumer protected with `Mode.Ignore` could
  end up beside a second, reordered one. The 1.0.6-pre.0 pre-release briefly did this, and it was reverted
  before release.
- **The cache's `SaveChangesAsync()` is emitted even when "Automatically persist unit of work" is off.**
  That setting stops the generator saving the data stores, because the handler saves them itself. The cache
  scope is still opened, so without the flush every queued cache write was discarded on dispose (up to
  1.0.5). The shared-project copy never had the setting check.

## Module Interactions
- **`Intent.AspNetCore.DistributedCaching`** — its `CONTEXT.md` records the cache scope semantics the chain
  relies on, and the known gap when `Intent.EntityFrameworkCore`'s external-transaction early return skips the
  whole chain.
