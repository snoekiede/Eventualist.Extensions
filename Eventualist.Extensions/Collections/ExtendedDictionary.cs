using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Eventualist.Extensions.Collections
{
    /// <summary>
    /// Thread-safe dictionary built via composition over <see cref="ConcurrentDictionary{TKey, TValue}"/>
    /// that provides default-value lookups and key access without exceptions for missing keys.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary</typeparam>
    public class ExtendedDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>
        where TKey : notnull
    {
        private readonly ConcurrentDictionary<TKey, TValue> _dictionary;

        /// <summary>
        /// Initializes an empty thread-safe dictionary using the default equality comparer.
        /// </summary>
        public ExtendedDictionary()
        {
            _dictionary = new ConcurrentDictionary<TKey, TValue>();
        }

        /// <summary>
        /// Initializes an empty thread-safe dictionary using the specified equality comparer.
        /// </summary>
        /// <param name="comparer">The equality comparer to use for keys</param>
        public ExtendedDictionary(IEqualityComparer<TKey> comparer)
        {
            _dictionary = new ConcurrentDictionary<TKey, TValue>(comparer);
        }

        /// <summary>
        /// Initializes an empty thread-safe dictionary with the specified initial capacity.
        /// </summary>
        /// <param name="capacity">The initial number of entries the dictionary can contain</param>
        public ExtendedDictionary(int capacity)
        {
            _dictionary = new ConcurrentDictionary<TKey, TValue>(Environment.ProcessorCount, capacity);
        }

        /// <summary>
        /// Initializes the thread-safe dictionary with the entries from the specified collection.
        /// </summary>
        /// <param name="collection">The collection whose entries are copied</param>
        public ExtendedDictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection)
        {
            _dictionary = new ConcurrentDictionary<TKey, TValue>(collection);
        }

        /// <summary>
        /// Initializes an empty thread-safe dictionary with the specified capacity and equality comparer.
        /// </summary>
        /// <param name="capacity">The initial number of entries the dictionary can contain</param>
        /// <param name="comparer">The equality comparer to use for keys</param>
        public ExtendedDictionary(int capacity, IEqualityComparer<TKey> comparer)
        {
            _dictionary = new ConcurrentDictionary<TKey, TValue>(Environment.ProcessorCount, capacity, comparer);
        }

        /// <summary>
        /// Initializes the thread-safe dictionary with entries from the specified collection and equality comparer.
        /// </summary>
        /// <param name="collection">The collection whose entries are copied</param>
        /// <param name="comparer">The equality comparer to use for keys</param>
        public ExtendedDictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection, IEqualityComparer<TKey> comparer)
        {
            _dictionary = new ConcurrentDictionary<TKey, TValue>(collection, comparer);
        }

        /// <summary>
        /// Initializes an empty thread-safe dictionary with the specified concurrency level and initial capacity.
        /// </summary>
        /// <param name="concurrencyLevel">The estimated number of threads that will update the dictionary concurrently</param>
        /// <param name="capacity">The initial number of entries the dictionary can contain</param>
        public ExtendedDictionary(int concurrencyLevel, int capacity)
        {
            _dictionary = new ConcurrentDictionary<TKey, TValue>(concurrencyLevel, capacity);
        }

        /// <summary>
        /// Initializes an empty thread-safe dictionary with the specified concurrency level, capacity, and equality comparer.
        /// </summary>
        /// <param name="concurrencyLevel">The estimated number of threads that will update the dictionary concurrently</param>
        /// <param name="capacity">The initial number of entries the dictionary can contain</param>
        /// <param name="comparer">The equality comparer to use for keys</param>
        public ExtendedDictionary(int concurrencyLevel, int capacity, IEqualityComparer<TKey> comparer)
        {
            _dictionary = new ConcurrentDictionary<TKey, TValue>(concurrencyLevel, capacity, comparer);
        }

        /// <summary>
        /// Gets the value associated with the specified key, or a supplied default value when the key is not found; setting always stores the value.
        /// </summary>
        /// <param name="key">The key of the value to get or set</param>
        /// <param name="defaultValue">The default value to return if the key is not found</param>
        /// <returns>The value associated with the key, or the default value if the key is not found</returns>
        /// <exception cref="ArgumentNullException">Thrown when key is null</exception>
        public TValue this[TKey key, TValue defaultValue]
        {
            get => _dictionary.TryGetValue(key, out TValue? value) ? value : defaultValue;
            set => _dictionary[key] = value;
        }

        /// <summary>
        /// Gets the value associated with the specified key, or the type's default value when the key is not found; setting always stores the value.
        /// </summary>
        /// <remarks>
        /// This concrete indexer returns <see langword="default"/> when the key is absent and is annotated with <see cref="MaybeNullAttribute"/>
        /// so nullable analysis warns callers to handle potential <see langword="null"/> values.
        /// Accessing through <see cref="IDictionary{TKey, TValue}"/> or <see cref="IReadOnlyDictionary{TKey, TValue}"/>
        /// follows the standard .NET contract and throws <see cref="KeyNotFoundException"/> for missing keys.
        /// </remarks>
        /// <param name="key">The key of the value to get or set</param>
        /// <returns>The value associated with the key, or the default value for the type if the key is not found</returns>
        /// <exception cref="ArgumentNullException">Thrown when key is null</exception>
        [MaybeNull]
        public TValue this[TKey key]
        {
            get => _dictionary.TryGetValue(key, out TValue? value) ? value : default;
            set => _dictionary[key] = value!;
        }

        TValue IDictionary<TKey, TValue>.this[TKey key]
        {
            get => _dictionary[key];
            set => _dictionary[key] = value;
        }

        TValue IReadOnlyDictionary<TKey, TValue>.this[TKey key] => _dictionary[key];

        /// <inheritdoc />
        public ICollection<TKey> Keys => _dictionary.Keys;

        /// <inheritdoc />
        public ICollection<TValue> Values => _dictionary.Values;

        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => _dictionary.Keys;

        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => _dictionary.Values;

        /// <inheritdoc />
        public int Count => _dictionary.Count;

        /// <summary>
        /// Gets a value that indicates whether the dictionary is empty.
        /// </summary>
        public bool IsEmpty => _dictionary.IsEmpty;

        /// <inheritdoc />
        public bool IsReadOnly => false;

        /// <summary>
        /// Gets the value associated with the specified key or a default value if the key doesn't exist.
        /// </summary>
        /// <param name="key">The key of the value to get</param>
        /// <param name="defaultValue">The default value to return if the key is not found</param>
        /// <returns>The value associated with the key, or defaultValue if the key is not found</returns>
        /// <exception cref="ArgumentNullException">Thrown when key is null</exception>
        [Obsolete("Use CollectionExtensions.GetValueOrDefault() from System.Collections.Generic instead.")]
        public TValue GetValueOrDefault(TKey key, TValue defaultValue)
        {
            return _dictionary.TryGetValue(key, out TValue? value) ? value : defaultValue;
        }

        /// <summary>
        /// Gets the value associated with the specified key or the default value for the type if the key doesn't exist.
        /// </summary>
        /// <param name="key">The key of the value to get</param>
        /// <returns>The value associated with the key, or default(TValue) if the key is not found</returns>
        /// <exception cref="ArgumentNullException">Thrown when key is null</exception>
        [Obsolete("Use CollectionExtensions.GetValueOrDefault() from System.Collections.Generic instead.")]
        [return: MaybeNull]
        public TValue GetValueOrDefault(TKey key)
        {
            return _dictionary.TryGetValue(key, out TValue? value) ? value : default;
        }

        /// <summary>
        /// Adds a key/value pair to the dictionary if the key does not already exist.
        /// </summary>
        /// <param name="key">The key of the element to add</param>
        /// <param name="value">The value to be added if the key does not exist</param>
        /// <returns>The existing value if the key exists, otherwise the new value</returns>
        /// <exception cref="ArgumentNullException">Thrown when key is null</exception>
        public TValue GetOrAdd(TKey key, TValue value)
        {
            return _dictionary.GetOrAdd(key, value);
        }

        /// <summary>
        /// Adds a key/value pair to the dictionary by using the specified function if the key does not already exist.
        /// </summary>
        /// <param name="key">The key of the element to add</param>
        /// <param name="valueFactory">The function used to generate a value for the key</param>
        /// <returns>The value for the key, either existing or newly added</returns>
        /// <exception cref="ArgumentNullException">Thrown when key or valueFactory is null</exception>
        public TValue GetOrAdd(TKey key, Func<TKey, TValue> valueFactory)
        {
            ArgumentNullException.ThrowIfNull(valueFactory);
            return _dictionary.GetOrAdd(key, valueFactory);
        }

        /// <summary>
        /// Attempts to add the specified key and value to the dictionary.
        /// </summary>
        public bool TryAdd(TKey key, TValue value) => _dictionary.TryAdd(key, value);

        /// <summary>
        /// Attempts to remove and return the value that has the specified key.
        /// </summary>
        public bool TryRemove(TKey key, [MaybeNullWhen(false)] out TValue value) => _dictionary.TryRemove(key, out value);

        /// <summary>
        /// Updates the value associated with key to newValue if the existing value equals comparisonValue.
        /// </summary>
        public bool TryUpdate(TKey key, TValue newValue, TValue comparisonValue) =>
            _dictionary.TryUpdate(key, newValue, comparisonValue);

        /// <summary>
        /// Adds a key/value pair if the key does not already exist, or updates it using the specified function if it does.
        /// </summary>
        public TValue AddOrUpdate(TKey key, TValue addValue, Func<TKey, TValue, TValue> updateValueFactory) =>
            _dictionary.AddOrUpdate(key, addValue, updateValueFactory);

        /// <summary>
        /// Uses the specified functions to add a key/value pair if the key does not already exist, or to update it if it does.
        /// </summary>
        public TValue AddOrUpdate(TKey key, Func<TKey, TValue> addValueFactory, Func<TKey, TValue, TValue> updateValueFactory) =>
            _dictionary.AddOrUpdate(key, addValueFactory, updateValueFactory);

        /// <inheritdoc />
        public void Add(TKey key, TValue value) => ((IDictionary<TKey, TValue>)_dictionary).Add(key, value);

        /// <inheritdoc />
        public bool ContainsKey(TKey key) => _dictionary.ContainsKey(key);

        /// <inheritdoc />
        public bool Remove(TKey key) => _dictionary.TryRemove(key, out _);

        /// <inheritdoc />
        public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value) =>
            _dictionary.TryGetValue(key, out value);

        /// <inheritdoc />
        public void Clear() => _dictionary.Clear();

        /// <inheritdoc />
        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => _dictionary.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) =>
            ((ICollection<KeyValuePair<TKey, TValue>>)_dictionary).Add(item);

        bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
            ((ICollection<KeyValuePair<TKey, TValue>>)_dictionary).Contains(item);

        void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) =>
            ((ICollection<KeyValuePair<TKey, TValue>>)_dictionary).CopyTo(array, arrayIndex);

        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) =>
            ((ICollection<KeyValuePair<TKey, TValue>>)_dictionary).Remove(item);
    }
}
