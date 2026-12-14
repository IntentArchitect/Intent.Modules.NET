using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using EfCore.SecondLevelCaching.Application.Common.Interfaces;
using Intent.RoslynWeaver.Attributes;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.AspNetCore.DistributedCaching.DistributedCacheWithUnitOfWork", Version = "1.0")]

namespace EfCore.SecondLevelCaching.Infrastructure.Caching
{
    public class DistributedCacheWithUnitOfWork : IDistributedCacheWithUnitOfWork
    {
        private readonly AsyncLocal<ScopedData?> _scopedData = new AsyncLocal<ScopedData?>();
        private readonly IDistributedCache _distributedCache;
        private readonly ILogger<DistributedCacheWithUnitOfWork> _logger;

        public DistributedCacheWithUnitOfWork(IDistributedCache distributedCache, ILogger<DistributedCacheWithUnitOfWork> logger)
        {
            _distributedCache = distributedCache;
            _logger = logger;
        }

        public IDisposable EnableUnitOfWork()
        {
            var scope = new ScopedData(_scopedData.Value, EndScope);
            _scopedData.Value = scope;
            return scope;
        }

        public byte[]? Get(string key)
        {
            if (TryGetPendingValue(key, out var value))
            {
                return value;
            }
            return _distributedCache.Get(key);
        }

        public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            if (TryGetPendingValue(key, out var value))
            {
                return value;
            }
            return await _distributedCache.GetAsync(key, token);
        }

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
        {
            ThrowIfNull(key, nameof(key));
            ThrowIfNull(value, nameof(value));
            ThrowIfNull(options, nameof(options));

            var scope = GetActiveScope();

            if (scope == null)
            {
                _distributedCache.Set(key, value, options);
                return;
            }

            scope.Defer(nameof(Set), key, cancellationToken => _distributedCache.SetAsync(key, value, options, cancellationToken));
            scope.PendingValues[key] = value;
        }

        public async Task SetAsync(
            string key,
            byte[] value,
            DistributedCacheEntryOptions options,
            CancellationToken token = default)
        {
            ThrowIfNull(key, nameof(key));
            ThrowIfNull(value, nameof(value));
            ThrowIfNull(options, nameof(options));

            var scope = GetActiveScope();

            if (scope == null)
            {
                await _distributedCache.SetAsync(key, value, options, token);
                return;
            }

            scope.Defer(nameof(Set), key, cancellationToken => _distributedCache.SetAsync(key, value, options, cancellationToken));
            scope.PendingValues[key] = value;
        }

        public void Refresh(string key)
        {
            ThrowIfNull(key, nameof(key));

            var scope = GetActiveScope();

            if (scope == null)
            {
                _distributedCache.Refresh(key);
                return;
            }

            scope.Defer(nameof(Refresh), key, cancellationToken => _distributedCache.RefreshAsync(key, cancellationToken));
        }

        public async Task RefreshAsync(string key, CancellationToken token = default)
        {
            ThrowIfNull(key, nameof(key));

            var scope = GetActiveScope();

            if (scope == null)
            {
                await _distributedCache.RefreshAsync(key, token);
                return;
            }

            scope.Defer(nameof(Refresh), key, cancellationToken => _distributedCache.RefreshAsync(key, cancellationToken));
        }

        public void Remove(string key)
        {
            ThrowIfNull(key, nameof(key));

            var scope = GetActiveScope();

            if (scope == null)
            {
                _distributedCache.Remove(key);
                return;
            }

            scope.Defer(nameof(Remove), key, cancellationToken => _distributedCache.RemoveAsync(key, cancellationToken));
            scope.PendingValues[key] = null;
        }

        public async Task RemoveAsync(string key, CancellationToken token = default)
        {
            ThrowIfNull(key, nameof(key));

            var scope = GetActiveScope();

            if (scope == null)
            {
                await _distributedCache.RemoveAsync(key, token);
                return;
            }

            scope.Defer(nameof(Remove), key, cancellationToken => _distributedCache.RemoveAsync(key, cancellationToken));
            scope.PendingValues[key] = null;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var scope = _scopedData.Value;

            if (scope == null || !scope.IsActive)
            {
                return;
            }

            // Mark the scope saved first: writes made from here on go to the enclosing scope, or straight to the cache.
            scope.Complete();
            var enclosingScope = FindActiveScope(scope.Parent);

            if (enclosingScope != null)
            {
                // A nested unit of work only commits with the one enclosing it, so its writes move there.
                scope.MoveTo(enclosingScope);
                return;
            }

            // The outermost unit of work has committed, so every queued action must run: the caller's cancellation
            // token is deliberately not used, and a failing action is logged so the remaining ones still run.
            while (scope.Actions.TryDequeue(out var action))
            {
                try
                {
                    await action.Execute(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to {Operation} distributed cache key {Key} after the unit of work committed. The entry may be stale until it expires.", action.Operation, action.Key);
                }
            }
        }

        private ScopedData? GetActiveScope()
        {
            return FindActiveScope(_scopedData.Value);
        }

        private static ScopedData? FindActiveScope(ScopedData? scope)
        {
            while (scope != null && !scope.IsActive)
            {
                scope = scope.Parent;
            }

            return scope;
        }

        private bool TryGetPendingValue(string key, out byte[]? value)
        {
            var scope = GetActiveScope();

            while (scope != null)
            {
                if (scope.IsActive && scope.PendingValues.TryGetValue(key, out value))
                {
                    return true;
                }

                scope = scope.Parent;
            }

            value = null;
            return false;
        }

        private void EndScope(ScopedData scope)
        {
            if (_scopedData.Value == scope)
            {
                _scopedData.Value = scope.Parent;
            }
        }

        private static void ThrowIfNull(object? argument, string parameterName)
        {
            if (argument == null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }

        private sealed class ScopedData : IDisposable
        {
            private readonly Action<ScopedData> _onDispose;
            private bool _completed;
            private bool _disposed;

            public ScopedData(ScopedData? parent, Action<ScopedData> onDispose)
            {
                Parent = parent;
                _onDispose = onDispose;
            }

            public ScopedData? Parent { get; }
            public ConcurrentQueue<PendingAction> Actions { get; } = new ConcurrentQueue<PendingAction>();
            public ConcurrentDictionary<string, byte[]?> PendingValues { get; } = new ConcurrentDictionary<string, byte[]?>();
            public bool IsActive => !_completed && !_disposed;

            public void Defer(string operation, string key, Func<CancellationToken, Task> execute)
            {
                Actions.Enqueue(new PendingAction(operation, key, execute));
            }

            public void Complete()
            {
                _completed = true;
            }

            public void MoveTo(ScopedData target)
            {
                while (Actions.TryDequeue(out var action))
                {
                    target.Actions.Enqueue(action);
                }

                foreach (var pendingValue in PendingValues)
                {
                    target.PendingValues[pendingValue.Key] = pendingValue.Value;
                }
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _onDispose(this);

                // Release what an unsaved scope queued: an inactive scope is never read again.
                while (Actions.TryDequeue(out _))
                {
                }
                PendingValues.Clear();
            }
        }
        private sealed class PendingAction
        {
            public PendingAction(string operation, string key, Func<CancellationToken, Task> execute)
            {
                Operation = operation;
                Key = key;
                Execute = execute;
            }

            public string Operation { get; }
            public string Key { get; }
            public Func<CancellationToken, Task> Execute { get; }
        }
    }
}