using System;
using System.Collections.Generic;
using System.Linq;

namespace Eventualist.Extensions.Collections
{
    /// <summary>
    /// Extension methods for collections and enumerables
    /// </summary>
    public static class CollectionExtensions
    {
        
        extension<T>(IEnumerable<T> collection)
        {
            /// <summary>
            /// Returns true if the collection is empty
            /// </summary>
            /// <returns>True if empty, false otherwise</returns>
            /// <exception cref="ArgumentNullException">Thrown when collection is null</exception>
            [Obsolete("Use !collection.Any() instead.")]
            public bool IsEmpty()
            {
                ArgumentNullException.ThrowIfNull(collection);
                return !collection.Any();
            }

            /// <summary>
            /// Returns true if the collection is not empty
            /// </summary>
            /// <typeparam name="T">The type of the collection elements</typeparam>
            /// <returns>True if not empty, false otherwise</returns>
            /// <exception cref="ArgumentNullException">Thrown when collection is null</exception>
            [Obsolete("Use collection.Any() instead.")]
            public bool IsNotEmpty()
            {
                ArgumentNullException.ThrowIfNull(collection);
                return collection.Any();
            }

            /// <summary>
            /// Creates a string containing the elements ordered by a key and separated by the specified separator
            /// </summary>
            /// <typeparam name="TKey">The type of the sorting key</typeparam>
            /// <param name="keySelector">The selector used for the key</param>
            /// <param name="separator">The separator to use between elements</param>
            /// <param name="elementStringSelector">Optional function to convert each element to string</param>
            /// <returns>A string containing the ordered collection elements</returns>
            /// <exception cref="ArgumentNullException">Thrown when collection or keySelector is null</exception>
            public string CreateOrderedString<TKey>(
                Func<T, TKey> keySelector,
                string separator = ",",
                Func<T, string>? elementStringSelector = null)
            {
                ArgumentNullException.ThrowIfNull(collection);
                ArgumentNullException.ThrowIfNull(keySelector);

                var orderedList = collection.OrderBy(keySelector);

                if (elementStringSelector != null)
                {
                    return string.Join(separator, orderedList.Select(elementStringSelector));
                }

                return string.Join(separator, orderedList);
            }

            /// <summary>
            /// Divides a collection into groups of the specified maximum size
            /// </summary>
            /// <param name="groupSize">The maximum size of each group</param>
            /// <returns>An enumerable of groups, each containing at most <paramref name="groupSize"/> elements</returns>
            /// <exception cref="ArgumentNullException">Thrown when collection is null</exception>
            /// <exception cref="ArgumentOutOfRangeException">Thrown when groupSize is less than 1</exception>
            [Obsolete("Use Enumerable.Chunk() instead.")]
            public IEnumerable<IEnumerable<T>> Divide(int groupSize = 3)
            {
                ArgumentNullException.ThrowIfNull(collection);

                if (groupSize < 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(groupSize), "Group size must be at least 1");
                }

                return collection.Chunk(groupSize);
            }

            /// <summary>
            /// Determines whether the collection contains all of the specified items.
            /// </summary>
            /// <param name="items">The items to check for</param>
            /// <returns>True if all items are present, otherwise false</returns>
            /// <exception cref="ArgumentNullException">Thrown when collection or items is null</exception>
            /// <example>
            /// <code>
            /// var numbers = new[] { 1, 2, 3, 4, 5 };
            /// numbers.ContainsAll(2, 4) // Returns true
            /// numbers.ContainsAll(2, 6) // Returns false
            /// </code>
            /// </example>
            public bool ContainsAll(params T[] items)
            {
                return collection.ContainsAll((IEnumerable<T>)items, comparer: null);
            }

            /// <summary>
            /// Determines whether the collection contains all of the specified items using an optional equality comparer.
            /// </summary>
            /// <param name="items">The items to check for</param>
            /// <param name="comparer">Optional equality comparer for matching elements</param>
            /// <returns>True if all items are present, otherwise false</returns>
            /// <exception cref="ArgumentNullException">Thrown when collection or items is null</exception>
            public bool ContainsAll(IEnumerable<T> items, IEqualityComparer<T>? comparer = null)
            {
                ArgumentNullException.ThrowIfNull(collection);
                ArgumentNullException.ThrowIfNull(items);

                if (items is ICollection<T> itemCollection && itemCollection.Count == 0)
                {
                    return true;
                }

                var effectiveComparer = comparer ?? EqualityComparer<T>.Default;
                if (collection is HashSet<T> hashSet && Equals(hashSet.Comparer, effectiveComparer))
                {
                    foreach (var item in items)
                    {
                        if (!hashSet.Contains(item))
                        {
                            return false;
                        }
                    }

                    return true;
                }

                var remaining = new HashSet<T>(items, effectiveComparer);
                if (remaining.Count == 0)
                {
                    return true;
                }

                foreach (var element in collection)
                {
                    if (remaining.Remove(element) && remaining.Count == 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        extension<T>(IEnumerable<T?> collection) where T : class
        {
            /// <summary>
            /// Filters null values out of a collection of nullable reference types
            /// </summary>
            /// <returns>An enumerable containing only the non-null elements from the collection</returns>
            /// <exception cref="ArgumentNullException">Thrown when collection is null</exception>
            /// <example>
            /// <code>
            /// IEnumerable&lt;string?&gt; items = new[] { "a", null, "b", null, "c" };
            /// IEnumerable&lt;string&gt; filtered = items.WhereNotNull(); // Returns ["a", "b", "c"]
            /// </code>
            /// </example>
            public IEnumerable<T> WhereNotNull()
            {
                ArgumentNullException.ThrowIfNull(collection);
                return FilterNotNull(collection);
            }
        }

        extension<T>(IEnumerable<T?> collection) where T : struct
        {
            /// <summary>
            /// Filters null values out of a collection of nullable value types
            /// </summary>
            /// <returns>An enumerable containing the unwrapped non-null values from the collection</returns>
            /// <exception cref="ArgumentNullException">Thrown when collection is null</exception>
            /// <example>
            /// <code>
            /// IEnumerable&lt;int?&gt; items = new int?[] { 1, null, 2, null, 3 };
            /// IEnumerable&lt;int&gt; filtered = items.WhereNotNull(); // Returns [1, 2, 3]
            /// </code>
            /// </example>
            public IEnumerable<T> WhereNotNull()
            {
                ArgumentNullException.ThrowIfNull(collection);
                return FilterNotNullValues(collection);
            }
        }

        private static IEnumerable<T> FilterNotNull<T>(IEnumerable<T?> collection) where T : class
        {
            foreach (var item in collection)
            {
                if (item is not null)
                {
                    yield return item;
                }
            }
        }

        private static IEnumerable<T> FilterNotNullValues<T>(IEnumerable<T?> collection) where T : struct
        {
            foreach (var item in collection)
            {
                if (item.HasValue)
                {
                    yield return item.Value;
                }
            }
        }
    }
}
