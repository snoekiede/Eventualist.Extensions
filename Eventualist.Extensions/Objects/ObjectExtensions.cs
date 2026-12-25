using System;
using System.Runtime.CompilerServices;

namespace Eventualist.Extensions.Objects
{
    /// <summary>
    /// Extension methods for object types
    /// </summary>
    public static class ObjectExtensions
    {
        extension<T>(T? value) where T : class
        {
            /// <summary>
            /// Determines whether an object is null
            /// </summary>
            /// <returns>True if the object is null, otherwise false</returns>
            /// <example>
            /// <code>
            /// string? text = null;
            /// text.IsNull() // Returns true
            /// "hello".IsNull() // Returns false
            /// </code>
            /// </example>
            [Obsolete("Use 'value is null' instead.")]
            public bool IsNull()
            {
                return value is null;
            }

            /// <summary>
            /// Determines whether an object is not null
            /// </summary>
            /// <returns>True if the object is not null, otherwise false</returns>
            /// <example>
            /// <code>
            /// string? text = "hello";
            /// text.IsNotNull() // Returns true
            /// ((string?)null).IsNotNull() // Returns false
            /// </code>
            /// </example>
            [Obsolete("Use 'value is not null' instead.")]
            public bool IsNotNull()
            {
                return value is not null;
            }

            /// <summary>
            /// Throws an ArgumentNullException if the object is null, optionally with a custom message
            /// </summary>
            /// <param name="message">The custom error message</param>
            /// <param name="paramName">The name of the parameter (automatically captured)</param>
            /// <returns>The non-null object</returns>
            /// <exception cref="ArgumentNullException">Thrown when the object is null</exception>
            /// <example>
            /// <code>
            /// string? text = GetText();
            /// var upper = text.ThrowIfNull().ToUpperInvariant();
            /// </code>
            /// </example>
            public T ThrowIfNull(
                string? message = null,
                [CallerArgumentExpression(nameof(value))] string? paramName = null)
            {
                if (value is null)
                {
                    throw message is null
                        ? new ArgumentNullException(paramName)
                        : new ArgumentNullException(paramName, message);
                }

                return value;
            }
        }
    }
}
