using System;
using System.Threading;
using System.Threading.Tasks;
using Intent.RoslynWeaver.Attributes;
using Microsoft.Extensions.Caching.Distributed;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.AspNetCore.DistributedCaching.DistributedCacheWithUnitOfWorkInterface", Version = "1.0")]

namespace EfCore.SecondLevelCaching.Application.Common.Interfaces
{
    public interface IDistributedCacheWithUnitOfWork : IDistributedCache
    {
        /// <summary>
        /// Starts a unit of work for the current async flow: until <see cref="SaveChangesAsync"/> is called, writes
        /// (Set, Refresh and Remove) are queued instead of reaching the cache, and reads see the queued values.
        /// Units of work can be nested: a nested one hands its queued writes to the one enclosing it when saved,
        /// and only the outermost one writes them to the cache.
        /// </summary>
        /// <returns>Ends the unit of work when disposed. Writes still queued in it are discarded.</returns>
        IDisposable EnableUnitOfWork();
        /// <summary>
        /// Saves the current unit of work. Call it once the work it covers has committed. In the outermost unit of
        /// work this runs every queued write against the cache: it ignores cancellation, and logs a failing write
        /// instead of throwing, so the remaining writes still run. Later writes go to the enclosing unit of work,
        /// or straight to the cache when there is none.
        /// </summary>
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}