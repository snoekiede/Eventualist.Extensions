using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace Eventualist.Extensions.Functions
{
    /// <summary>
    /// Extension methods for function memoization and manipulation
    /// </summary>
    public static class FunctionExtensions
    {
        extension<TResult>(Func<TResult> function)
        {
            /// <summary>
            /// Creates a memoized version of a parameterless function that caches its result.
            /// By default, exceptions are not cached so transient failures are retried on subsequent calls.
            /// </summary>
            /// <remarks>
            /// When memoizing an asynchronous delegate (e.g., <c>Func&lt;Task&lt;T&gt;&gt;</c>), the returned <c>Task</c> instance is cached synchronously.
            /// Faulted or canceled tasks remain cached even when <paramref name="cacheExceptions"/> is <see langword="false"/>, because the delegate itself
            /// returned the task without throwing synchronously. Avoid memoizing <c>ValueTask&lt;T&gt;</c>, as it must not be awaited multiple times.
            /// </remarks>
            /// <param name="cacheExceptions">Whether to cache synchronous exceptions thrown by the function (default: false)</param>
            /// <returns>A memoized version of the function</returns>
            /// <exception cref="ArgumentNullException">Thrown when function is null</exception>
            public Func<TResult> Memoize(bool cacheExceptions = false)
            {
                ArgumentNullException.ThrowIfNull(function);

                Lazy<TResult> CreateLazy() => new(function, LazyThreadSafetyMode.ExecutionAndPublication);
                var lazy = CreateLazy();

                return () =>
                {
                    var current = Volatile.Read(ref lazy);
                    try
                    {
                        return current.Value;
                    }
                    catch when (!cacheExceptions)
                    {
                        Interlocked.CompareExchange(ref lazy, CreateLazy(), current);
                        throw;
                    }
                };
            }
        }

        extension<TParam, TResult>(Func<TParam, TResult> function) where TParam : notnull
        {
            /// <summary>
            /// Creates a memoized version of a function with one parameter.
            /// By default, exceptions are not cached so transient failures are retried on subsequent calls.
            /// </summary>
            /// <remarks>
            /// When memoizing an asynchronous delegate (e.g., <c>Func&lt;TParam, Task&lt;T&gt;&gt;</c>), the returned <c>Task</c> instance is cached synchronously.
            /// Faulted or canceled tasks remain cached even when <paramref name="cacheExceptions"/> is <see langword="false"/>, because the delegate itself
            /// returned the task without throwing synchronously. Avoid memoizing <c>ValueTask&lt;T&gt;</c>, as it must not be awaited multiple times.
            /// </remarks>
            /// <param name="comparer">Optional custom equality comparer for the parameter</param>
            /// <param name="cacheExceptions">Whether to cache synchronous exceptions thrown by the function (default: false)</param>
            /// <returns>A memoized version of the function</returns>
            /// <exception cref="ArgumentNullException">Thrown when function is null</exception>
            public Func<TParam, TResult> Memoize(
                IEqualityComparer<TParam>? comparer = null,
                bool cacheExceptions = false)
            {
                ArgumentNullException.ThrowIfNull(function);

                var cache = new ConcurrentDictionary<TParam, Lazy<TResult>>(comparer ?? EqualityComparer<TParam>.Default);

                return param => GetOrAddMemoized(cache, param, function, cacheExceptions);
            }

            /// <summary>
            /// Creates a thread-safe memoized function that caches results for a limited time,
            /// deduplicating concurrent recomputations per key, evicting expired entries, and optionally bounding cache size.
            /// </summary>
            /// <remarks>
            /// Intended for small-to-moderate caches (up to a few thousand entries). Normal lookups and non-evicting insertions
            /// are O(1) on average, while periodic expired-entry sweeps (every 64 writes) and overflow eviction scan the cache
            /// in O(n) time. When <paramref name="maxCacheSize"/> is exceeded, eviction uses approximate LRU ordering based on
            /// last-accessed timestamps (approximate under concurrency or identical timestamps) and never evicts in-flight
            /// computations. For very large, high-churn caches, prefer a dedicated cache such as <c>MemoryCache</c>.
            /// <para>
            /// When memoizing an asynchronous delegate (e.g., <c>Func&lt;TParam, Task&lt;T&gt;&gt;</c>), the returned <c>Task</c> instance is cached synchronously:
            /// faulted or canceled tasks remain cached until expiration even when <paramref name="cacheExceptions"/> is <see langword="false"/>,
            /// and the expiration window starts when the task is returned rather than when it completes.
            /// Avoid memoizing <c>ValueTask&lt;T&gt;</c>, as it must not be awaited multiple times.
            /// </para>
            /// </remarks>
            /// <param name="expiration">The positive time period after which cached values expire</param>
            /// <param name="maxCacheSize">Optional maximum number of entries to retain in the cache</param>
            /// <param name="comparer">Optional custom equality comparer for the parameter</param>
            /// <param name="timeProvider">Optional time provider for deterministic clock control (defaults to <see cref="TimeProvider.System"/>)</param>
            /// <param name="cacheExceptions">Whether to cache exceptions until expiration (default: false)</param>
            /// <returns>A time-limited memoized version of the function</returns>
            /// <exception cref="ArgumentNullException">Thrown when function is null</exception>
            /// <exception cref="ArgumentOutOfRangeException">Thrown when expiration is zero or negative, or maxCacheSize is zero or negative</exception>
            public Func<TParam, TResult> MemoizeWithExpiration(
                TimeSpan expiration,
                int? maxCacheSize = null,
                IEqualityComparer<TParam>? comparer = null,
                TimeProvider? timeProvider = null,
                bool cacheExceptions = false)
            {
                ArgumentNullException.ThrowIfNull(function);

                if (expiration <= TimeSpan.Zero)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(expiration),
                        expiration,
                        "Expiration must be greater than TimeSpan.Zero.");
                }

                if (maxCacheSize.HasValue && maxCacheSize.Value <= 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(maxCacheSize),
                        maxCacheSize,
                        "Maximum cache size must be greater than zero.");
                }

                var clock = timeProvider ?? TimeProvider.System;
                var cache = new ConcurrentDictionary<TParam, ExpiringEntry<TResult>>(
                    comparer ?? EqualityComparer<TParam>.Default);
                int writeCount = 0;

                return param =>
                {
                    while (true)
                    {
                        var now = clock.GetUtcNow();

                        if (cache.TryGetValue(param, out var existing))
                        {
                            if (!existing.IsExpired(now))
                            {
                                existing.Touch(now);
                                return EvaluateEntry(cache, param, existing, cacheExceptions, maxCacheSize: null, clock);
                            }

                            var replacement = new ExpiringEntry<TResult>(() => function(param), expiration, clock, now);
                            if (cache.TryUpdate(param, replacement, existing))
                            {
                                MaybeEvict(cache, now, maxCacheSize, ref writeCount, keepEntry: replacement);
                                return EvaluateEntry(cache, param, replacement, cacheExceptions, maxCacheSize, clock);
                            }

                            // Another thread updated or removed this key; retry.
                            continue;
                        }

                        var newEntry = new ExpiringEntry<TResult>(() => function(param), expiration, clock, now);
                        if (cache.TryAdd(param, newEntry))
                        {
                            MaybeEvict(cache, now, maxCacheSize, ref writeCount, keepEntry: newEntry);
                            return EvaluateEntry(cache, param, newEntry, cacheExceptions, maxCacheSize, clock);
                        }
                    }
                };
            }
        }

        extension<TParam1, TParam2, TResult>(Func<TParam1, TParam2, TResult> function)
        {
            /// <summary>
            /// Creates a memoized version of a function with two parameters.
            /// By default, exceptions are not cached so transient failures are retried on subsequent calls.
            /// </summary>
            /// <param name="cacheExceptions">Whether to cache exceptions thrown by the function (default: false)</param>
            /// <returns>A memoized version of the function</returns>
            /// <exception cref="ArgumentNullException">Thrown when function is null</exception>
            public Func<TParam1, TParam2, TResult> Memoize(bool cacheExceptions = false)
            {
                ArgumentNullException.ThrowIfNull(function);

                var cache = new ConcurrentDictionary<(TParam1, TParam2), Lazy<TResult>>();

                return (param1, param2) =>
                    GetOrAddMemoized(cache, (param1, param2), k => function(k.Item1, k.Item2), cacheExceptions);
            }
        }

        extension<TParam1, TParam2, TParam3, TResult>(Func<TParam1, TParam2, TParam3, TResult> function)
        {
            /// <summary>
            /// Creates a memoized version of a function with three parameters.
            /// By default, exceptions are not cached so transient failures are retried on subsequent calls.
            /// </summary>
            /// <param name="cacheExceptions">Whether to cache exceptions thrown by the function (default: false)</param>
            /// <returns>A memoized version of the function</returns>
            /// <exception cref="ArgumentNullException">Thrown when function is null</exception>
            public Func<TParam1, TParam2, TParam3, TResult> Memoize(bool cacheExceptions = false)
            {
                ArgumentNullException.ThrowIfNull(function);

                var cache = new ConcurrentDictionary<(TParam1, TParam2, TParam3), Lazy<TResult>>();

                return (param1, param2, param3) =>
                    GetOrAddMemoized(cache, (param1, param2, param3), k => function(k.Item1, k.Item2, k.Item3), cacheExceptions);
            }
        }

        extension<TParam1, TParam2, TParam3, TParam4, TResult>(
            Func<TParam1, TParam2, TParam3, TParam4, TResult> function)
        {
            /// <summary>
            /// Creates a memoized version of a function with four parameters.
            /// By default, exceptions are not cached so transient failures are retried on subsequent calls.
            /// </summary>
            /// <param name="cacheExceptions">Whether to cache exceptions thrown by the function (default: false)</param>
            /// <returns>A memoized version of the function</returns>
            /// <exception cref="ArgumentNullException">Thrown when function is null</exception>
            public Func<TParam1, TParam2, TParam3, TParam4, TResult> Memoize(bool cacheExceptions = false)
            {
                ArgumentNullException.ThrowIfNull(function);

                var cache = new ConcurrentDictionary<(TParam1, TParam2, TParam3, TParam4), Lazy<TResult>>();

                return (param1, param2, param3, param4) =>
                    GetOrAddMemoized(cache, (param1, param2, param3, param4),
                        k => function(k.Item1, k.Item2, k.Item3, k.Item4), cacheExceptions);
            }
        }

        extension<TParam1, TParam2, TParam3, TParam4, TParam5, TResult>(
            Func<TParam1, TParam2, TParam3, TParam4, TParam5, TResult> function)
        {
            /// <summary>
            /// Creates a memoized version of a function with five parameters.
            /// By default, exceptions are not cached so transient failures are retried on subsequent calls.
            /// </summary>
            /// <param name="cacheExceptions">Whether to cache exceptions thrown by the function (default: false)</param>
            /// <returns>A memoized version of the function</returns>
            /// <exception cref="ArgumentNullException">Thrown when function is null</exception>
            public Func<TParam1, TParam2, TParam3, TParam4, TParam5, TResult> Memoize(bool cacheExceptions = false)
            {
                ArgumentNullException.ThrowIfNull(function);

                var cache = new ConcurrentDictionary<(TParam1, TParam2, TParam3, TParam4, TParam5), Lazy<TResult>>();

                return (param1, param2, param3, param4, param5) =>
                    GetOrAddMemoized(cache, (param1, param2, param3, param4, param5),
                        k => function(k.Item1, k.Item2, k.Item3, k.Item4, k.Item5), cacheExceptions);
            }
        }

        extension<TParam1, TParam2, TParam3, TParam4, TParam5, TParam6, TResult>(
            Func<TParam1, TParam2, TParam3, TParam4, TParam5, TParam6, TResult> function)
        {
            /// <summary>
            /// Creates a memoized version of a function with six parameters.
            /// By default, exceptions are not cached so transient failures are retried on subsequent calls.
            /// </summary>
            /// <param name="cacheExceptions">Whether to cache exceptions thrown by the function (default: false)</param>
            /// <returns>A memoized version of the function</returns>
            /// <exception cref="ArgumentNullException">Thrown when function is null</exception>
            public Func<TParam1, TParam2, TParam3, TParam4, TParam5, TParam6, TResult> Memoize(bool cacheExceptions = false)
            {
                ArgumentNullException.ThrowIfNull(function);

                var cache = new ConcurrentDictionary<(TParam1, TParam2, TParam3, TParam4, TParam5, TParam6), Lazy<TResult>>();

                return (param1, param2, param3, param4, param5, param6) =>
                    GetOrAddMemoized(cache, (param1, param2, param3, param4, param5, param6),
                        k => function(k.Item1, k.Item2, k.Item3, k.Item4, k.Item5, k.Item6), cacheExceptions);
            }
        }

        extension<TParam, TIntermediate>(Func<TParam, TIntermediate> first)
        {
            /// <summary>
            /// Composes two functions, passing the result of the first to the second
            /// </summary>
            /// <param name="second">The second function to apply to the result of the first</param>
            /// <returns>A composed function</returns>
            public Func<TParam, TResult> Compose<TResult>(Func<TIntermediate, TResult> second)
            {
                ArgumentNullException.ThrowIfNull(first);
                ArgumentNullException.ThrowIfNull(second);

                return param => second(first(param));
            }
        }

        private static TResult GetOrAddMemoized<TKey, TResult>(
            ConcurrentDictionary<TKey, Lazy<TResult>> cache,
            TKey key,
            Func<TKey, TResult> factory,
            bool cacheExceptions) where TKey : notnull
        {
            var lazy = cache.GetOrAdd(
                key,
                k => new Lazy<TResult>(() => factory(k), LazyThreadSafetyMode.ExecutionAndPublication));

            try
            {
                return lazy.Value;
            }
            catch when (!cacheExceptions)
            {
                cache.TryRemove(new KeyValuePair<TKey, Lazy<TResult>>(key, lazy));
                throw;
            }
        }

        private static TResult EvaluateEntry<TParam, TResult>(
            ConcurrentDictionary<TParam, ExpiringEntry<TResult>> cache,
            TParam key,
            ExpiringEntry<TResult> entry,
            bool cacheExceptions,
            int? maxCacheSize,
            TimeProvider clock) where TParam : notnull
        {
            try
            {
                return entry.GetValue();
            }
            catch when (!cacheExceptions)
            {
                cache.TryRemove(new KeyValuePair<TParam, ExpiringEntry<TResult>>(key, entry));
                throw;
            }
            finally
            {
                if (maxCacheSize.HasValue && cache.Count > maxCacheSize.Value)
                {
                    SweepExpired(cache, clock.GetUtcNow(), keepEntry: entry);
                    if (cache.Count > maxCacheSize.Value)
                    {
                        EvictOverflow(cache, maxCacheSize.Value, keepEntry: entry);
                    }
                }
            }
        }

        private static void MaybeEvict<TParam, TResult>(
            ConcurrentDictionary<TParam, ExpiringEntry<TResult>> cache,
            DateTimeOffset now,
            int? maxCacheSize,
            ref int writeCount,
            ExpiringEntry<TResult> keepEntry) where TParam : notnull
        {
            const int sweepInterval = 64;
            bool shouldSweepExpired =
                (Interlocked.Increment(ref writeCount) % sweepInterval == 0) ||
                (maxCacheSize.HasValue && cache.Count > maxCacheSize.Value);

            if (!shouldSweepExpired)
            {
                return;
            }

            SweepExpired(cache, now, keepEntry);

            if (maxCacheSize.HasValue && cache.Count > maxCacheSize.Value)
            {
                EvictOverflow(cache, maxCacheSize.Value, keepEntry);
            }
        }

        private static void SweepExpired<TParam, TResult>(
            ConcurrentDictionary<TParam, ExpiringEntry<TResult>> cache,
            DateTimeOffset now,
            ExpiringEntry<TResult> keepEntry) where TParam : notnull
        {
            foreach (var pair in cache)
            {
                if (!ReferenceEquals(pair.Value, keepEntry) && pair.Value.IsExpired(now))
                {
                    cache.TryRemove(pair);
                }
            }
        }

        private static void EvictOverflow<TParam, TResult>(
            ConcurrentDictionary<TParam, ExpiringEntry<TResult>> cache,
            int maxCacheSize,
            ExpiringEntry<TResult> keepEntry) where TParam : notnull
        {
            while (cache.Count > maxCacheSize)
            {
                bool foundVictim = false;
                KeyValuePair<TParam, ExpiringEntry<TResult>> victim = default;
                long oldestTicks = long.MaxValue;

                foreach (var pair in cache)
                {
                    // Never evict the entry we are keeping or any entry whose computation is still in-flight
                    if (ReferenceEquals(pair.Value, keepEntry) || !pair.Value.IsCompleted)
                    {
                        continue;
                    }

                    var accessedTicks = pair.Value.LastAccessedTicks;
                    if (accessedTicks < oldestTicks)
                    {
                        oldestTicks = accessedTicks;
                        victim = pair;
                        foundVictim = true;
                    }
                }

                if (!foundVictim || !cache.TryRemove(victim))
                {
                    break;
                }
            }
        }

        private sealed class ExpiringEntry<TResult>
        {
            private readonly Lazy<TResult> _lazy;
            private long _expiresAtTicks = long.MaxValue;
            private long _lastAccessedTicks;
            private volatile bool _completed;

            public ExpiringEntry(
                Func<TResult> factory,
                TimeSpan expiration,
                TimeProvider timeProvider,
                DateTimeOffset createdAt)
            {
                _lastAccessedTicks = createdAt.UtcTicks;
                _lazy = new Lazy<TResult>(() =>
                {
                    try
                    {
                        return factory();
                    }
                    finally
                    {
                        Volatile.Write(ref _expiresAtTicks, timeProvider.GetUtcNow().Add(expiration).UtcTicks);
                        _completed = true;
                    }
                }, LazyThreadSafetyMode.ExecutionAndPublication);
            }

            public bool IsCompleted => _completed;

            public long LastAccessedTicks => Volatile.Read(ref _lastAccessedTicks);

            public bool IsExpired(DateTimeOffset now) =>
                _completed && now.UtcTicks >= Volatile.Read(ref _expiresAtTicks);

            public void Touch(DateTimeOffset now) =>
                Volatile.Write(ref _lastAccessedTicks, now.UtcTicks);

            public TResult GetValue() => _lazy.Value;
        }
    }
}
