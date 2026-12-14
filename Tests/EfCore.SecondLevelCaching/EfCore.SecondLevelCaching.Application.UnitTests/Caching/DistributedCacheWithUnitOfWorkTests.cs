#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EfCore.SecondLevelCaching.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EfCore.SecondLevelCaching.Application.UnitTests.Caching
{
    /// <summary>
    /// Regression tests for the generated <see cref="DistributedCacheWithUnitOfWork"/>:
    /// the <see cref="DistributedCacheEntryOptions"/> a caller passes to Set/SetAsync must reach the underlying
    /// cache whether the write happens immediately or is deferred until the unit of work commits, and the
    /// flush after commit must run every queued action even when the token is cancelled or an action fails.
    /// Nested units of work must keep their own writes, hand them to the enclosing one when saved, and leave
    /// only the outermost one to write to the cache.
    /// </summary>
    public class DistributedCacheWithUnitOfWorkTests
    {
        private static readonly TimeSpan Expiry = TimeSpan.FromMinutes(5);

        private static DistributedCacheEntryOptions CreateOptions() => new() { AbsoluteExpirationRelativeToNow = Expiry };

        private static DistributedCacheWithUnitOfWork CreateSut(IDistributedCache cache, ILogger<DistributedCacheWithUnitOfWork>? logger = null)
            => new(cache, logger ?? NullLogger<DistributedCacheWithUnitOfWork>.Instance);

        [Fact]
        public async Task SetAsync_PassesOptionsThrough_WhenNoUnitOfWork()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            await sut.SetAsync("key", new byte[] { 1 }, CreateOptions(), TestContext.Current.CancellationToken);

            // Assert
            var call = Assert.Single(cache.SetCalls);
            Assert.Equal(Expiry, call.Options.AbsoluteExpirationRelativeToNow);
        }

        [Fact]
        public async Task SetAsync_PassesOptionsOnCommit_WhenInsideUnitOfWork()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            using (sut.EnableUnitOfWork())
            {
                await sut.SetAsync("key", new byte[] { 1 }, CreateOptions(), TestContext.Current.CancellationToken);
                Assert.Empty(cache.SetCalls); // deferred until commit
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Assert
            var call = Assert.Single(cache.SetCalls);
            Assert.Equal(Expiry, call.Options.AbsoluteExpirationRelativeToNow);
        }

        [Fact]
        public async Task Set_PassesOptionsOnCommit_WhenInsideUnitOfWork()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            using (sut.EnableUnitOfWork())
            {
                sut.Set("key", new byte[] { 1 }, CreateOptions());
                Assert.Empty(cache.SetCalls); // deferred until commit
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Assert
            var call = Assert.Single(cache.SetCalls);
            Assert.Equal(Expiry, call.Options.AbsoluteExpirationRelativeToNow);
        }

        [Fact]
        public async Task SaveChangesAsync_RunsEveryQueuedAction_WhenTokenIsCancelled()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);
            using var cts = new CancellationTokenSource();

            // Act
            using (sut.EnableUnitOfWork())
            {
                await sut.RemoveAsync("first", TestContext.Current.CancellationToken);
                await sut.RemoveAsync("second", TestContext.Current.CancellationToken);
                cts.Cancel(); // e.g. the client disconnected after the database commit
                await sut.SaveChangesAsync(cts.Token);
            }

            // Assert
            Assert.Equal(new[] { "first", "second" }, cache.RemoveCalls.ConvertAll(c => c.Key));
            Assert.All(cache.RemoveCalls, c => Assert.False(c.Token.IsCancellationRequested));
        }

        [Fact]
        public async Task SaveChangesAsync_RunsRemainingActionsAndLogs_WhenOneActionFails()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            cache.FailingKeys.Add("first");
            var logger = new RecordingLogger();
            var sut = CreateSut(cache, logger);

            // Act
            using (sut.EnableUnitOfWork())
            {
                await sut.RemoveAsync("first", TestContext.Current.CancellationToken);
                await sut.RemoveAsync("second", TestContext.Current.CancellationToken);
                await sut.RemoveAsync("third", TestContext.Current.CancellationToken);
                var exception = await Record.ExceptionAsync(() => sut.SaveChangesAsync(TestContext.Current.CancellationToken));
                Assert.Null(exception); // the data is already committed, so the call must not fail
            }

            // Assert
            Assert.Equal(new[] { "second", "third" }, cache.RemoveCalls.ConvertAll(c => c.Key));
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Error, entry.Level);
            Assert.IsType<InvalidOperationException>(entry.Exception);
            Assert.Contains("Remove", entry.Message);
            Assert.Contains("first", entry.Message);
        }

        [Fact]
        public async Task SaveChangesAsync_InNestedUnitOfWork_DefersWritesToOutermost()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            using (sut.EnableUnitOfWork())
            {
                await sut.RemoveAsync("outer-before", TestContext.Current.CancellationToken);

                // e.g. a command handler sending another command through the unit of work behaviour
                await RunNestedUnitOfWorkAsync(sut, () => sut.RemoveAsync("inner", TestContext.Current.CancellationToken));
                Assert.Empty(cache.RemoveCalls); // the outer unit of work has not committed yet

                await sut.RemoveAsync("outer-after", TestContext.Current.CancellationToken);
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Assert
            Assert.Equal(new[] { "outer-before", "inner", "outer-after" }, cache.RemoveCalls.ConvertAll(c => c.Key));
        }

        [Fact]
        public async Task Dispose_OfSynchronouslyNestedUnitOfWork_KeepsOuterWrites()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            using (sut.EnableUnitOfWork())
            {
                await sut.RemoveAsync("outer", TestContext.Current.CancellationToken);
                using (sut.EnableUnitOfWork())
                {
                    await sut.RemoveAsync("inner", TestContext.Current.CancellationToken);
                    await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
                }

                Assert.Empty(cache.RemoveCalls);
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Assert
            Assert.Equal(new[] { "outer", "inner" }, cache.RemoveCalls.ConvertAll(c => c.Key));
        }

        [Fact]
        public async Task Dispose_OfNestedUnitOfWorkWithoutSave_DiscardsOnlyItsOwnWrites()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            using (sut.EnableUnitOfWork())
            {
                await sut.RemoveAsync("outer", TestContext.Current.CancellationToken);
                await Assert.ThrowsAsync<InvalidOperationException>(() => RunNestedUnitOfWorkAsync(sut, async () =>
                {
                    await sut.RemoveAsync("inner", TestContext.Current.CancellationToken);
                    throw new InvalidOperationException("The nested command failed.");
                }));

                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Assert
            Assert.Equal(new[] { "outer" }, cache.RemoveCalls.ConvertAll(c => c.Key));
        }

        [Fact]
        public async Task Writes_AfterSaveChangesAsync_GoStraightToTheCache()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            using (sut.EnableUnitOfWork())
            {
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
                await sut.RemoveAsync("late", TestContext.Current.CancellationToken);

                // Assert
                Assert.Equal(new[] { "late" }, cache.RemoveCalls.ConvertAll(c => c.Key));
            }
        }

        [Fact]
        public async Task Writes_AfterUnitOfWorkIsDisposed_GoStraightToTheCache()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            using (sut.EnableUnitOfWork())
            {
            }

            await sut.RemoveAsync("after", TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(new[] { "after" }, cache.RemoveCalls.ConvertAll(c => c.Key));
        }

        [Fact]
        public async Task Get_ReturnsQueuedValues_FromEnclosingAndNestedUnitsOfWork()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            cache.Store["key"] = new byte[] { 0 };
            var sut = CreateSut(cache);

            // Act / Assert
            using (sut.EnableUnitOfWork())
            {
                await sut.SetAsync("key", new byte[] { 1 }, CreateOptions(), TestContext.Current.CancellationToken);

                await RunNestedUnitOfWorkAsync(sut, async () =>
                {
                    Assert.Equal(new byte[] { 1 }, await sut.GetAsync("key", TestContext.Current.CancellationToken));
                    await sut.RemoveAsync("key", TestContext.Current.CancellationToken);
                    Assert.Null(sut.Get("key")); // the queued remove hides the committed value
                });

                Assert.Null(await sut.GetAsync("key", TestContext.Current.CancellationToken));
                Assert.Equal(new byte[] { 0 }, cache.Store["key"]); // nothing written yet
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            Assert.False(cache.Store.ContainsKey("key"));
        }

        [Fact]
        public async Task Writes_FromParallelTasksInOneUnitOfWork_AreAllQueued()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);
            const int count = 200;

            // Act
            using (sut.EnableUnitOfWork())
            {
                var writes = new List<Task>();
                for (var i = 0; i < count; i++)
                {
                    var key = $"key-{i}";
                    writes.Add(Task.Run(() => sut.SetAsync(key, new byte[] { 1 }, CreateOptions(), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken));
                }

                await Task.WhenAll(writes);
                Assert.Empty(cache.SetCalls);
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Assert
            Assert.Equal(count, cache.SetCalls.Count);
        }

        [Fact]
        public async Task SetAsync_ThrowsAtTheCall_WhenArgumentIsNullInsideUnitOfWork()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act / Assert
            using (sut.EnableUnitOfWork())
            {
                var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => sut.SetAsync("key", new byte[] { 1 }, null!, TestContext.Current.CancellationToken));
                Assert.Equal("options", exception.ParamName);
                Assert.Throws<ArgumentNullException>(() => sut.Set(null!, new byte[] { 1 }, CreateOptions()));
                await Assert.ThrowsAsync<ArgumentNullException>(() => sut.RemoveAsync(null!, TestContext.Current.CancellationToken));
            }
        }

        [Fact]
        public async Task Dispose_CalledTwice_DoesNotEndTheEnclosingUnitOfWork()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            using (sut.EnableUnitOfWork())
            {
                var inner = sut.EnableUnitOfWork();
                inner.Dispose();
                inner.Dispose();

                await sut.RemoveAsync("outer", TestContext.Current.CancellationToken);
                Assert.Empty(cache.RemoveCalls); // still deferred by the outer unit of work
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Assert
            Assert.Equal(new[] { "outer" }, cache.RemoveCalls.ConvertAll(c => c.Key));
        }

        [Fact]
        public async Task Refresh_InsideUnitOfWork_IsDeferredUntilCommit()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);

            // Act
            using (sut.EnableUnitOfWork())
            {
                sut.Refresh("sync");
                await sut.RefreshAsync("async", TestContext.Current.CancellationToken);
                Assert.Empty(cache.RefreshCalls); // deferred until commit
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Assert
            Assert.Equal(new[] { "sync", "async" }, cache.RefreshCalls.ConvertAll(c => c.Key));
        }

        [Fact]
        public async Task Writes_FromParallelNestedUnitsOfWork_AreAllWrittenByTheOutermost()
        {
            // Arrange
            var cache = new RecordingDistributedCache();
            var sut = CreateSut(cache);
            const int count = 50;

            // Act
            using (sut.EnableUnitOfWork())
            {
                var commands = new List<Task>();
                for (var i = 0; i < count; i++)
                {
                    var key = $"key-{i}";
                    // e.g. a handler sending several commands with Task.WhenAll
                    commands.Add(Task.Run(() => RunNestedUnitOfWorkAsync(sut, () => sut.RemoveAsync(key, TestContext.Current.CancellationToken)), TestContext.Current.CancellationToken));
                }

                await Task.WhenAll(commands);
                Assert.Empty(cache.RemoveCalls); // the outer unit of work has not committed yet
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Assert
            Assert.Equal(count, cache.RemoveCalls.Count);
            Assert.Equal(count, new HashSet<string>(cache.RemoveCalls.ConvertAll(c => c.Key)).Count);
        }

        /// <summary>
        /// Mirrors what the unit of work behaviour does for a command: an async method with its own unit of work,
        /// saved only when the body succeeds.
        /// </summary>
        private static async Task RunNestedUnitOfWorkAsync(DistributedCacheWithUnitOfWork sut, Func<Task> body)
        {
            using (sut.EnableUnitOfWork())
            {
                await body();
                await sut.SaveChangesAsync(TestContext.Current.CancellationToken);
            }
        }

        private sealed class RecordingLogger : ILogger<DistributedCacheWithUnitOfWork>
        {
            public sealed record Entry(LogLevel Level, Exception? Exception, string Message);

            public List<Entry> Entries { get; } = new();

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => Entries.Add(new Entry(logLevel, exception, formatter(state, exception)));
        }
    }
}
