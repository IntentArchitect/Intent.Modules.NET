# Context: Intent.AspNetCore.DistributedCaching

## Purpose
Registers an `IDistributedCache` provider (in-memory or StackExchange Redis) and generates
`IDistributedCacheWithUnitOfWork` / `DistributedCacheWithUnitOfWork`, a wrapper that can defer cache
writes until a unit of work commits, plus typed `Get`/`Set` extension methods over it.

## Invariants & Constraints
- **A deferred (queued) cache call must capture every argument of the immediate call, `options` included.**
  Inside `EnableUnitOfWork()`, `Set`/`SetAsync`/`Refresh*`/`Remove*` enqueue a lambda that runs on
  `SaveChangesAsync()`. `Microsoft.Extensions.Caching.Abstractions` has convenience overloads
  (`SetAsync(key, value, token)`) that compile without `options` and silently substitute an empty
  `DistributedCacheEntryOptions` (no expiry). Up to 1.1.0 both queued `SetAsync` calls hit that overload,
  so entries written inside a unit of work never expired; fixed in 1.1.1. Nothing at compile time catches
  this, so the behaviour is guarded by the regression tests in the
  `Tests/EfCore.SecondLevelCaching` test app (`EfCore.SecondLevelCaching.Application.UnitTests/Caching`).
- **`SaveChangesAsync()` is post-commit, so it must flush every queued action and must not throw.**
  The unit of work behaviours call it after `transaction.Complete()` / the data source save, so by then the
  data is committed and the cache has to catch up whatever happens. Up to 1.1.1 the flush loop checked
  the caller's cancellation token (a client disconnect after commit skipped every queued remove, silently)
  and let the first failing action throw (the rest were never run, and the caller saw an error for committed
  data). From 1.1.2 each action runs with `CancellationToken.None`, and failures are logged through
  `ILogger<DistributedCacheWithUnitOfWork>` and swallowed. Decision (client-suggested): log and continue,
  rather than aggregate and rethrow, because no caller can do anything useful with a post-commit cache
  failure; the cost is that a failed entry stays stale until it expires. Guarded by the same regression tests.
- **Every `EnableUnitOfWork()` gets its own scope, and only the outermost one writes to the cache.**
  Scopes form a parent chain held in the `AsyncLocal`. A nested scope's `SaveChangesAsync()` moves its queue
  and pending values into the nearest active enclosing scope; the outermost one flushes. A scope disposed
  without saving discards only its own writes. Under the default EF ambient `TransactionScope` the enclosing
  commit then fails too (an inner scope that does not complete aborts the ambient transaction); without one,
  the enclosing unit of work can still commit, and the discarded writes are exactly the ones whose data was
  never saved. Up to 1.1.1 `EnableUnitOfWork()`
  reused the existing scope (`??=`), so a nested command flushed the outer writes before the outer commit,
  and a synchronously nested `Dispose` nulled the outer queue. Rejected: a depth counter on one shared
  scope, because it cannot discard a failed inner scope's writes alone, and cannot tell an inner save
  from the outer one.
- **Scope state lives in the scope, not in the `AsyncLocal` value.** A scope is inactive once saved
  (`Complete()`) or disposed, and every lookup walks up past inactive scopes. `Dispose` only pops the
  `AsyncLocal` if that scope is still the current value, because a sync `EnableUnitOfWork()` changes the
  caller's context while a `Dispose` in another async context cannot. So an out-of-order or
  other-context `Dispose` leaves at worst a stale inactive reference, never a lost or shared queue.
- **Writes after the outermost `SaveChangesAsync()` go straight to the cache.** Before 1.1.2 they
  were queued into a scope that was never flushed again.
- **The queue is a `ConcurrentQueue`**, because the `AsyncLocal` flows into parallel child tasks
  (`Task.WhenAll` in a handler) that write into the same scope. That makes concurrent writers safe, not
  writes that race `SaveChangesAsync()` itself: one that lands while the queue is being drained may miss
  the flush. Not locked further, because a handler awaits its parallel work before returning; the README
  and release notes say writes must finish before the save.
- **The post-commit flush is not bounded.** It runs with `CancellationToken.None` and no timeout of its own,
  as the client asked; the cache client's own timeouts (for example Redis `syncTimeout`/`asyncTimeout`) are
  what bound it. Adding a bound is an open decision for the user, not an oversight.
- **Arguments are validated at the call, not at flush.** A deferred write with a null key/value/options
  would otherwise only fail after commit, where failures are logged and swallowed. `ThrowIfNull` is a
  private helper because `ArgumentNullException.ThrowIfNull` needs .NET 6, and the module still supports
  older target frameworks (it carries `netstandard2.0` package versions).
- **A disposed scope drops its queue and pending values.** It is never read again, so this only releases
  memory if something still references it (for example a stale `AsyncLocal` value in another context).
- Queued writes are always flushed through the async API, so a synchronous `Set` inside a unit of work
  reaches the cache as `SetAsync`. This is by design (the queue holds `Func<CancellationToken, Task>`).

## Module Interactions
- **Unit of work behaviours** — the shared `PersistenceUnitOfWork` code (`Intent.Modules.Common.UnitOfWork`,
  `Intent.Modules.UnitOfWork.Persistence.Shared`) that the unit of work behaviours are built from looks up
  this module's templates by id, and when present wraps every command in `EnableUnitOfWork()` … `SaveChangesAsync()`. So the deferred path is the normal
  path for cache writes made in command handlers, not an opt-in edge case, and any defect in it affects
  every consumer that has both modules installed.
  - From `Intent.Common.UnitOfWork` 1.0.6 (and `Intent.Aws.Lambda.Functions.Dispatch.Services` 1.0.4) the
    cache is the **outermost** link of that chain, so it flushes after every data store (EF, Cosmos, Mongo,
    Dapr, …) has saved. Before, it sat just outside EF only, and flushed before the document stores saved.
    Its `SaveChangesAsync()` is also emitted when the Unit of Work setting "Automatically persist unit of
    work" is off: the handler then saves the data itself, and without the flush every queued write was
    discarded on dispose. The flush then runs whenever the command completes without throwing, even if
    the handler chose not to save, because the generator cannot see that choice.
- **Known limitation — external EF transaction.** `Intent.EntityFrameworkCore`'s
  `UnitOfWorkExternalTransactionExtension` inserts an early return at the top of the MediatR / Mediator
  `UnitOfWorkBehaviour` when `HasDbTransaction()` is true (a caller already opened an EF transaction). That
  path runs the handler and saves without `EnableUnitOfWork()`, so cache writes in it go straight to the
  cache, before the caller's transaction commits. Decision (user, this change): document it, do not fix it
  here. A fix belongs in that extension, and the caller who owns the transaction is the one who knows when
  it commits.
