### Version 1.1.3

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Caching.Abstractions` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `Microsoft.Extensions.Caching.Memory` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `Microsoft.Extensions.Caching.StackExchangeRedis` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)

### Version 1.1.2

- Fixed: `DistributedCacheWithUnitOfWork.SaveChangesAsync` silently skipped every queued cache operation when its cancellation token was already cancelled, for example when the client disconnected just after the database commit. It now runs them all, because the data is already committed.
- Fixed: a queued cache operation that threw in `SaveChangesAsync` stopped the operations behind it and failed a call whose data was already committed. Each failure is now logged as an error and the remaining operations still run. `DistributedCacheWithUnitOfWork` now takes an `ILogger<DistributedCacheWithUnitOfWork>` constructor parameter, which dependency injection supplies; code that constructs it by hand must pass one. The log entry names the operation and the cache key.
- Fixed: nested units of work (for example a command handler that sends another command) shared one queue, so the inner unit of work wrote the outer one's queued changes to the cache before the outer one committed, and a nested unit of work in the same method could drop the outer one's queue when disposed. Each `EnableUnitOfWork()` now has its own queue: a nested unit of work hands its changes to the enclosing one when saved, only the outermost one writes to the cache, and a nested unit of work disposed without saving discards only its own changes.
- Fixed: writes from parallel tasks inside one unit of work could corrupt the queue, which is now safe for concurrent writers. Those writes should still finish before `SaveChangesAsync` is called.
- Fixed: a write made after `SaveChangesAsync`, but before the unit of work was disposed, was queued and never written. It now goes straight to the cache (or to the enclosing unit of work).
- Improvement: `Set`, `Refresh` and `Remove` reject a null key, value or options with `ArgumentNullException` when called, as the underlying cache does, instead of failing after commit.
- Improvement: `IDistributedCacheWithUnitOfWork` documents its unit of work behaviour in XML comments.
- Improvement: Documented that the cache's unit of work runs after every data store has saved from `Intent.Common.UnitOfWork` 1.0.6, and that a command run inside a caller's own Entity Framework transaction writes to the cache directly.

### Version 1.1.1

- Fixed: `DistributedCacheWithUnitOfWork` dropped the `DistributedCacheEntryOptions` passed to `Set`/`SetAsync` inside a unit of work (including every command wrapped by the unit of work behaviour), so entries written on commit never expired.

### Version 1.1.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Caching.Abstractions` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
  - `Microsoft.Extensions.Caching.Memory` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
  - `Microsoft.Extensions.Caching.StackExchangeRedis` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (netstandard2.0)

### Version 1.0.9

- Improvement: Updated NuGet package versions.

### Version 1.0.8

- Fixed: Minimum client version.

### Version 1.0.7

- Improvement: Updated NuGet package versions.

### Version 1.0.6

- Improvement: Updated NuGet package versions.

### Version 1.0.5

- Improvement: Updated module documentation to use centralized documentation site.

### Version 1.0.4

- Improvement: Updated NuGet package versions.

### Version 1.0.3

- Improvement: Updated NuGet package versions.

### Version 1.0.2

- Improvement: Updated NuGet package versions.

### Version 1.0.1

- Improvement: Updated NuGet package versions.

### Version 1.0.0

- Improvement: Updated NuGet package versions.
- Improvement: Included module help topic.
- Improvement: Updated NuGet package versions.
- Improvement: Updated module NuGet packages infrastructure.
Initial release.
