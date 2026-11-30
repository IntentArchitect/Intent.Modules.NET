#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;

namespace EfCore.SecondLevelCaching.Application.UnitTests.Caching
{
    /// <summary>
    /// An <see cref="IDistributedCache"/> that records every write and remove, including the
    /// <see cref="DistributedCacheEntryOptions"/> and <see cref="CancellationToken"/> it was given, so tests can
    /// assert on what reached the cache. Values written are kept in <see cref="Store"/>, which reads come from.
    /// Keys in <see cref="FailingKeys"/> make a remove throw.
    /// </summary>
    public sealed class RecordingDistributedCache : IDistributedCache
    {
        public sealed record SetCall(string Method, string Key, byte[] Value, DistributedCacheEntryOptions Options);

        public sealed record RemoveCall(string Key, CancellationToken Token);

        public List<SetCall> SetCalls { get; } = new();

        public List<RemoveCall> RemoveCalls { get; } = new();

        public sealed record RefreshCall(string Method, string Key);

        public List<RefreshCall> RefreshCalls { get; } = new();

        public Dictionary<string, byte[]> Store { get; } = new();

        public HashSet<string> FailingKeys { get; } = new();

        public byte[]? Get(string key) => Store.TryGetValue(key, out var value) ? value : null;

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult(Get(key));

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
        {
            SetCalls.Add(new SetCall(nameof(Set), key, value, options));
            Store[key] = value;
        }

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            SetCalls.Add(new SetCall(nameof(SetAsync), key, value, options));
            Store[key] = value;
            return Task.CompletedTask;
        }

        public void Refresh(string key) => RefreshCalls.Add(new RefreshCall(nameof(Refresh), key));

        public Task RefreshAsync(string key, CancellationToken token = default)
        {
            RefreshCalls.Add(new RefreshCall(nameof(RefreshAsync), key));
            return Task.CompletedTask;
        }

        public void Remove(string key) => RemoveAsync(key).GetAwaiter().GetResult();

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            if (FailingKeys.Contains(key))
            {
                throw new InvalidOperationException($"Simulated cache fault removing '{key}'.");
            }

            token.ThrowIfCancellationRequested();
            RemoveCalls.Add(new RemoveCall(key, token));
            Store.Remove(key);
            return Task.CompletedTask;
        }
    }
}
