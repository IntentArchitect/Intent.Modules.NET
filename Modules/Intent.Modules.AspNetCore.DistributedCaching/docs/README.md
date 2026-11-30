# Intent.AspNetCore.DistributedCaching

This module enables support for [distributed caching](https://learn.microsoft.com/aspnet/core/performance/caching/distributed) for an application through the [`IDistributedCache`](https://learn.microsoft.com/dotnet/api/microsoft.extensions.caching.distributed.idistributedcache) and [`IDistributedCacheWithUnitOfWork`](#the-idistributedcachewithunitofwork-interface) interfaces. A distributed cache is a cache shared by multiple app servers, typically maintained as an external service to the app servers that access it.

## Settings

![Screenshot of settings for the module](images/settings.png)

### Provider

Used to select the implementation to be registered for `IDistributedCache`, at present the following options are available:

- [Memory](https://learn.microsoft.com/aspnet/core/performance/caching/distributed#distributed-memory-cache)
- [Stack Exchange Redis](https://learn.microsoft.com/aspnet/core/performance/caching/distributed#distributed-redis-cache)

Please log on issue on our [Github Support](https://github.com/IntentArchitect/Support) should you require a different provider.

## The `IDistributedCacheWithUnitOfWork` interface

This interface can be used when mutations to the underlying `IDistributedCache` should not be persisted until the `SaveChangesAsync()` method on it is used. This would be used in cases where you only want to persist data after all other work, including persistence to a database, has been completed, for scenarios like preventing the cache being mutated prior to an attempt to save to the database which fails.

The `IDistributedCacheWithUnitOfWork` interface is registered as a singleton to allow it to be used by other singletons, but uses [`AsyncLocal<T>`](https://learn.microsoft.com/dotnet/api/system.threading.asynclocal-1) to allow isolation when used by different services and scopes.

`IDistributedCacheWithUnitOfWork` does not enable unit of work unless its `EnableUnitOfWork()` is used. `EnableUnitOfWork()` returns an `IDisposable` which must be used to release `AsyncLocal<T>` values.

Inside a unit of work, `Set`, `Refresh` and `Remove` are queued, and `Get` returns the queued value for a key that has one. Units of work can be nested, for example when a command handler sends another command: a nested unit of work hands its queued changes to the one enclosing it when saved, only the outermost one writes them to the cache, and a nested unit of work disposed without being saved discards only its own changes. Writes made after `SaveChangesAsync()` go straight to the cache, or to the enclosing unit of work. Parallel tasks may write inside one unit of work, but should finish before `SaveChangesAsync()` is called: a write that races the save itself may miss it.

`SaveChangesAsync()` is called after the unit of work has committed, so it runs every queued cache operation, even if the cancellation token passed to it has been cancelled. If one queued operation fails (for example a transient Redis fault), the failure is logged as an error through `ILogger<DistributedCacheWithUnitOfWork>`, the remaining operations still run, and `SaveChangesAsync()` does not throw. The affected cache entry may stay stale until it expires, or, for an entry stored without an expiry, until it is next written or removed, so give cached entries an expiry.

When the `Intent.Common.UnitOfWork` module's unit of work wraps a command (for example through the MediatR `UnitOfWorkBehaviour`), it opens the cache's unit of work outside every data store, so queued cache operations run only after all of them have saved. This needs `Intent.Common.UnitOfWork` 1.0.6 or later. The cache's `SaveChangesAsync()` is called whenever the command completes without throwing, even when "Automatically persist unit of work" is off and the handler saves its data stores itself, so a handler that decides not to save should not queue cache writes either.

> [!NOTE]
> When a caller has already started its own Entity Framework transaction, the `UnitOfWorkBehaviour` skips its own transaction and does not open the cache's unit of work. Cache writes made by that command then go straight to the cache, before the caller's transaction commits.

## The `DistributedCacheExtensions` class

These extension methods add convenient methods for JSON serializing into and out of DistributedCache.