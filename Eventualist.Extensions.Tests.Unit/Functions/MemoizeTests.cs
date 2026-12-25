using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Eventualist.Extensions.Functions;
using Xunit;

namespace Eventualist.Extensions.Tests.Unit.Functions
{
    public class MemoizeTests
    {
        private int _callCount;

        // Test functions with call counting
        int NoParams() { _callCount++; return 42; }
        int OneParam(int first) { _callCount++; return first + 42; }
        int TwoParams(int first, int second) { _callCount++; return first + second; }
        int ThreeParams(int first, int second, int third) { _callCount++; return first + second + third; }
        int FourParams(int first, int second, int third, int fourth) { _callCount++; return first + second + third + fourth; }
        int FiveParams(int first, int second, int third, int fourth, int fifth) { _callCount++; return first + second + third + fourth + fifth; }
        int SixParams(int first, int second, int third, int fourth, int fifth, int sixth) { _callCount++; return first + second + third + fourth + fifth + sixth; }

        private void ResetCallCount() => _callCount = 0;

        #region Basic Function Tests

        [Fact]
        public void TestNoParams()
        {
            ResetCallCount();
            Func<int> testFunction = NoParams;
            var memoizedFunction = testFunction.Memoize();

            // First call
            var result1 = memoizedFunction();
            Assert.Equal(42, result1);
            Assert.Equal(1, _callCount);

            // Second call should use cached result
            var result2 = memoizedFunction();
            Assert.Equal(42, result2);
            Assert.Equal(1, _callCount); // Count should still be 1
        }

        [Fact]
        public void TestOneParam()
        {
            ResetCallCount();
            Func<int, int> testFunction = OneParam;
            var memoizedFunction = testFunction.Memoize();

            // First call
            var result1 = memoizedFunction(3);
            Assert.Equal(45, result1);
            Assert.Equal(1, _callCount);

            // Same param should use cache
            var result2 = memoizedFunction(3);
            Assert.Equal(45, result2);
            Assert.Equal(1, _callCount);

            // Different param should recalculate
            var result3 = memoizedFunction(5);
            Assert.Equal(47, result3);
            Assert.Equal(2, _callCount);
        }

        [Fact]
        public void TestTwoParams()
        {
            ResetCallCount();
            Func<int, int, int> testFunction = TwoParams;
            var memoizedFunction = testFunction.Memoize();

            var result1 = memoizedFunction(1, 2);
            Assert.Equal(3, result1);
            Assert.Equal(1, _callCount);

            // Same params should use cache
            var result2 = memoizedFunction(1, 2);
            Assert.Equal(3, result2);
            Assert.Equal(1, _callCount);

            // Different params should recalculate
            var result3 = memoizedFunction(2, 3);
            Assert.Equal(5, result3);
            Assert.Equal(2, _callCount);
        }

        [Fact]
        public void TestThreeParams()
        {
            ResetCallCount();
            Func<int, int, int, int> testFunction = ThreeParams;
            var memoizedFunction = testFunction.Memoize();

            var result = memoizedFunction(1, 2, 3);
            Assert.Equal(6, result);

            // Call again with same params
            result = memoizedFunction(1, 2, 3);
            Assert.Equal(6, result);
            Assert.Equal(1, _callCount);
        }

        [Fact]
        public void TestFourParams()
        {
            ResetCallCount();
            Func<int, int, int, int, int> testFunction = FourParams;
            var memoizedFunction = testFunction.Memoize();

            var result = memoizedFunction(1, 2, 3, 4);
            Assert.Equal(10, result);

            // Call again with same params
            result = memoizedFunction(1, 2, 3, 4);
            Assert.Equal(10, result);
            Assert.Equal(1, _callCount);
        }

        [Fact]
        public void TestFiveParams()
        {
            ResetCallCount();
            Func<int, int, int, int, int, int> testFunction = FiveParams;
            var memoizedFunction = testFunction.Memoize();

            var result = memoizedFunction(1, 2, 3, 4, 5);
            Assert.Equal(15, result);

            // Call again with same params
            result = memoizedFunction(1, 2, 3, 4, 5);
            Assert.Equal(15, result);
            Assert.Equal(1, _callCount);
        }

        [Fact]
        public void TestSixParams()
        {
            ResetCallCount();
            Func<int, int, int, int, int, int, int> testFunction = SixParams;
            var memoizedFunction = testFunction.Memoize();

            var result = memoizedFunction(1, 2, 3, 4, 5, 6);
            Assert.Equal(21, result);

            // Call again with same params
            result = memoizedFunction(1, 2, 3, 4, 5, 6);
            Assert.Equal(21, result);
            Assert.Equal(1, _callCount);
        }

        #endregion

        #region Custom Equality Comparer Tests

        [Fact]
        public void TestWithCustomEqualityComparer()
        {
            ResetCallCount();

            // Case insensitive string comparer
            var comparer = StringComparer.OrdinalIgnoreCase;
            Func<string, string> stringFunc = s => { _callCount++; return s.ToUpper(); };

            var memoizedFunction = stringFunc.Memoize(comparer);

            // First call
            var result1 = memoizedFunction("test");
            Assert.Equal("TEST", result1);
            Assert.Equal(1, _callCount);

            // Different case should use cache with our comparer
            var result2 = memoizedFunction("TEST");
            Assert.Equal("TEST", result2);
            Assert.Equal(1, _callCount); // Should not increment

            // Different string should recalculate
            var result3 = memoizedFunction("other");
            Assert.Equal("OTHER", result3);
            Assert.Equal(2, _callCount);
        }

        #endregion

        #region MemoizeWithExpiration Tests

        private sealed class FakeTimeProvider(DateTimeOffset startTime) : TimeProvider
        {
            private DateTimeOffset _utcNow = startTime;

            public override DateTimeOffset GetUtcNow() => _utcNow;

            public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
        }

        [Fact]
        public void TestMemoizeWithExpiration()
        {
            ResetCallCount();

            var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            Func<int, int> testFunction = OneParam;
            var expiration = TimeSpan.FromMinutes(5);
            var memoizedFunction = testFunction.MemoizeWithExpiration(expiration, timeProvider: clock);

            // First call
            var result1 = memoizedFunction(5);
            Assert.Equal(47, result1);
            Assert.Equal(1, _callCount);

            // Call before expiration should use cache
            clock.Advance(TimeSpan.FromMinutes(4));
            var result2 = memoizedFunction(5);
            Assert.Equal(47, result2);
            Assert.Equal(1, _callCount);

            // Call at/after expiration should recalculate
            clock.Advance(TimeSpan.FromMinutes(1));
            var result3 = memoizedFunction(5);
            Assert.Equal(47, result3);
            Assert.Equal(2, _callCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-1000)]
        public void TestMemoizeWithExpiration_NonPositiveExpiration_ThrowsArgumentOutOfRangeException(int milliseconds)
        {
            Func<int, int> testFunction = OneParam;
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                testFunction.MemoizeWithExpiration(TimeSpan.FromMilliseconds(milliseconds)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void TestMemoizeWithExpiration_NonPositiveMaxCacheSize_ThrowsArgumentOutOfRangeException(int maxCacheSize)
        {
            Func<int, int> testFunction = OneParam;
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                testFunction.MemoizeWithExpiration(TimeSpan.FromSeconds(10), maxCacheSize: maxCacheSize));
        }

        [Fact]
        public void TestMemoizeWithExpiration_ConcurrentExpiredRecomputation_ExecutesOnlyOnce()
        {
            var timeout = TimeSpan.FromSeconds(5);
            var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            int calls = 0;
            using var entered = new ManualResetEventSlim(false);
            using var release = new ManualResetEventSlim(false);

            Func<int, int> expensiveFunction = x =>
            {
                var currentCall = Interlocked.Increment(ref calls);
                if (currentCall > 1)
                {
                    entered.Set();
                    Assert.True(release.Wait(timeout), "Timed out waiting for release gate.");
                }
                return x * 10 + currentCall;
            };

            var memoized = expensiveFunction.MemoizeWithExpiration(TimeSpan.FromSeconds(10), timeProvider: clock);

            // Populate initial cache entry
            Assert.Equal(51, memoized(5));
            Assert.Equal(1, Volatile.Read(ref calls));

            // Expire the entry
            clock.Advance(TimeSpan.FromSeconds(11));

            // Launch 20 dedicated worker threads hitting the expired key (avoids ThreadPool starvation on constrained CI runners)
            const int threadCount = 20;
            using var ready = new CountdownEvent(threadCount);
            using var startBarrier = new ManualResetEventSlim(false);
            var results = new int[threadCount];
            var tasks = Enumerable.Range(0, threadCount)
                .Select(i => Task.Factory.StartNew(() =>
                {
                    ready.Signal();
                    Assert.True(startBarrier.Wait(timeout), "Timed out waiting for start barrier.");
                    results[i] = memoized(5);
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))
                .ToArray();

            try
            {
                Assert.True(ready.Wait(timeout), "Timed out waiting for worker threads to start.");
                startBarrier.Set();
                Assert.True(entered.Wait(timeout), "Timed out waiting for recomputation to start.");
            }
            finally
            {
                startBarrier.Set();
                release.Set();
            }

            Assert.True(Task.WaitAll(tasks, timeout), "Timed out waiting for concurrent tasks to finish.");
            Assert.Equal(2, Volatile.Read(ref calls));
            Assert.All(results, r => Assert.Equal(52, r));
        }

        [Fact]
        public void TestMemoizeWithExpiration_MaxCacheSize_EvictsOldestEntries()
        {
            var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            int calls = 0;

            Func<int, int> func = x =>
            {
                calls++;
                return x * 2;
            };

            var memoized = func.MemoizeWithExpiration(
                TimeSpan.FromMinutes(10),
                maxCacheSize: 2,
                timeProvider: clock);

            Assert.Equal(2, memoized(1));
            clock.Advance(TimeSpan.FromSeconds(1));
            Assert.Equal(4, memoized(2));
            clock.Advance(TimeSpan.FromSeconds(1));
            // Touch key 1 so key 2 becomes the least recently used
            Assert.Equal(2, memoized(1));
            clock.Advance(TimeSpan.FromSeconds(1));
            // Adding key 3 should evict key 2
            Assert.Equal(6, memoized(3));
            Assert.Equal(3, calls);

            // Key 1 and 3 should still be cached
            Assert.Equal(2, memoized(1));
            Assert.Equal(6, memoized(3));
            Assert.Equal(3, calls);

            // Key 2 was evicted, so calling it recalculates
            Assert.Equal(4, memoized(2));
            Assert.Equal(4, calls);
        }

        [Fact]
        public void TestMemoize_TransientException_IsNotCachedByDefault()
        {
            int attempts = 0;
            Func<int, int> flaky = x =>
            {
                attempts++;
                if (attempts == 1)
                {
                    throw new InvalidOperationException("Transient failure");
                }
                return x * 3;
            };

            var memoized = flaky.Memoize();

            Assert.Throws<InvalidOperationException>(() => memoized(4));
            Assert.Equal(12, memoized(4));
            Assert.Equal(12, memoized(4));
            Assert.Equal(2, attempts);
        }

        [Fact]
        public void TestMemoize_WithCacheExceptionsTrue_CachesException()
        {
            int attempts = 0;
            Func<int, int> flaky = _ =>
            {
                attempts++;
                throw new InvalidOperationException("Permanent failure");
            };

            var memoized = flaky.Memoize(cacheExceptions: true);

            Assert.Throws<InvalidOperationException>(() => memoized(4));
            Assert.Throws<InvalidOperationException>(() => memoized(4));
            Assert.Equal(1, attempts);
        }

        [Fact]
        public void TestMemoizeWithExpiration_TransientException_IsNotCachedByDefault()
        {
            var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            int attempts = 0;

            Func<int, int> flaky = x =>
            {
                attempts++;
                if (attempts == 1)
                {
                    throw new InvalidOperationException("Transient failure");
                }
                return x * 5;
            };

            var memoized = flaky.MemoizeWithExpiration(TimeSpan.FromMinutes(5), timeProvider: clock);

            Assert.Throws<InvalidOperationException>(() => memoized(2));
            Assert.Equal(10, memoized(2));
            Assert.Equal(10, memoized(2));
            Assert.Equal(2, attempts);
        }

        [Fact]
        public void TestMemoizeWithExpiration_EvictionDoesNotBreakSingleFlightForInFlightKey_AndTrimsOnCompletion()
        {
            var timeout = TimeSpan.FromSeconds(5);
            var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            int key1Calls = 0;
            int key2Calls = 0;

            using var key1Entered = new ManualResetEventSlim(false);
            using var key1Release = new ManualResetEventSlim(false);
            using var threadCEntering = new ManualResetEventSlim(false);

            Func<int, int> func = key =>
            {
                if (key == 1)
                {
                    Interlocked.Increment(ref key1Calls);
                    key1Entered.Set();
                    Assert.True(key1Release.Wait(timeout), "Timed out waiting for key 1 release gate.");
                    return 100;
                }

                Interlocked.Increment(ref key2Calls);
                return 200;
            };

            var memoized = func.MemoizeWithExpiration(
                TimeSpan.FromMinutes(10),
                maxCacheSize: 1,
                timeProvider: clock);

            Task<int>? threadA = null;
            Thread? threadCThread = null;
            int threadCResult = 0;

            try
            {
                // Step 1: Thread A starts computing key 1 and blocks in-flight
                threadA = Task.Run(() => memoized(1));
                Assert.True(key1Entered.Wait(timeout), "Timed out waiting for Thread A to enter key 1 computation.");

                // Step 2-3: Thread B requests key 2 while key 1 is still in-flight (must not evict key 1)
                clock.Advance(TimeSpan.FromSeconds(1));
                Assert.Equal(200, memoized(2));
                Assert.Equal(1, Volatile.Read(ref key2Calls));

                // Step 4: Thread C starts and enters memoized(1) while Thread A is still blocked in-flight
                threadCThread = new Thread(() =>
                {
                    threadCEntering.Set();
                    threadCResult = memoized(1);
                })
                {
                    IsBackground = true
                };

                threadCThread.Start();
                Assert.True(threadCEntering.Wait(timeout), "Timed out waiting for Thread C to start.");

                // Wait until Thread C is blocked waiting on Thread A's in-flight Lazy<T>
                bool threadCBlocked = SpinWait.SpinUntil(
                    () => (threadCThread.ThreadState & ThreadState.WaitSleepJoin) != 0,
                    timeout);
                Assert.True(threadCBlocked, "Expected Thread C to block waiting on Thread A's in-flight computation.");
                Assert.Equal(1, Volatile.Read(ref key1Calls));

                // Step 5-6: Release Thread A; both Thread A and Thread C receive 100 from the single computation
                key1Release.Set();
                Assert.True(threadA.Wait(timeout), "Timed out waiting for Thread A.");
                Assert.True(threadCThread.Join(timeout), "Timed out waiting for Thread C.");

                Assert.Equal(100, threadA.Result);
                Assert.Equal(100, threadCResult);
                Assert.Equal(1, Volatile.Read(ref key1Calls));
            }
            finally
            {
                key1Release.Set();
                threadA?.Wait(timeout);
                threadCThread?.Join(timeout);
            }

            // Post-completion eviction should have trimmed cache back down to maxCacheSize = 1
            // (key 1 completed last, so key 2 was evicted and calling key 2 recomputes)
            Assert.Equal(100, memoized(1));
            Assert.Equal(1, Volatile.Read(ref key1Calls));

            Assert.Equal(200, memoized(2));
            Assert.Equal(2, Volatile.Read(ref key2Calls));
        }

        #endregion

        #region Compose Tests

        [Fact]
        public void TestCompose()
        {
            Func<int, int> addFive = x => x + 5;
            string Func(int x) => $"Number: {x}";

            var composed = addFive.Compose((Func<int, string>)Func);

            var result = composed(10);
            Assert.Equal("Number: 15", result);
        }

        [Fact]
        public void TestComposeWithMemoize()
        {
            ResetCallCount();

            Func<int, int> addFive = x => { _callCount++; return x + 5; };
            string S(int x) => $"Number: {x}";

            var composed = addFive.Compose((Func<int, string>)S);
            var memoized = composed.Memoize();

            // First call
            var result1 = memoized(10);
            Assert.Equal("Number: 15", result1);
            Assert.Equal(1, _callCount);

            // Second call with same input
            var result2 = memoized(10);
            Assert.Equal("Number: 15", result2);
            Assert.Equal(1, _callCount); // Should not change
        }

        #endregion

        #region Thread Safety Tests

        [Fact]
        public void TestThreadSafety()
        {
            var timeout = TimeSpan.FromSeconds(5);
            int calls = 0;
            using var entered = new ManualResetEventSlim(false);
            using var release = new ManualResetEventSlim(false);

            Func<int, int> slowFunction = x =>
            {
                Interlocked.Increment(ref calls);
                entered.Set();
                Assert.True(release.Wait(timeout), "Timed out waiting for release gate.");
                return x * 2;
            };

            var memoizedFunction = slowFunction.Memoize();

            const int threadCount = 10;
            using var ready = new CountdownEvent(threadCount);
            using var startBarrier = new ManualResetEventSlim(false);
            var tasks = Enumerable.Range(0, threadCount)
                .Select(_ => Task.Factory.StartNew(() =>
                {
                    ready.Signal();
                    Assert.True(startBarrier.Wait(timeout), "Timed out waiting for start barrier.");
                    var result = memoizedFunction(10);
                    Assert.Equal(20, result);
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))
                .ToArray();

            try
            {
                Assert.True(ready.Wait(timeout), "Timed out waiting for worker threads to start.");
                startBarrier.Set();
                Assert.True(entered.Wait(timeout), "Timed out waiting for computation to start.");
            }
            finally
            {
                startBarrier.Set();
                release.Set();
            }

            Assert.True(Task.WaitAll(tasks, timeout), "Timed out waiting for concurrent tasks to finish.");

            // Should only be calculated once
            Assert.Equal(1, Volatile.Read(ref calls));
        }

        #endregion

        #region Error Handling Tests

        [Fact]
        public void TestNullFunctionThrowsException()
        {
            Func<int, int> nullFunc = null!;

            Assert.Throws<ArgumentNullException>(() => nullFunc.Memoize());
        }

        [Fact]
        public void TestComposeWithNullFunctionsThrowsException()
        {
            Func<int, int> validFunc = x => x * 2;
            Func<int, string> nullFunc = null!;

            Assert.Throws<ArgumentNullException>(() => validFunc.Compose(nullFunc));
            Assert.Throws<ArgumentNullException>(() => nullFunc.Compose(x => x.ToString()));
        }

        #endregion
    }
}