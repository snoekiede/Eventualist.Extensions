using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Eventualist.Extensions.Strings
{
    /// <summary>
    /// Extension methods for string operations
    /// </summary>
    public static class StringExtensions
    {
        private static readonly FrozenSet<string> DefaultImageExtensions = new[]
        {
            "png", "jpg", "jpeg", "gif", "bmp", "tiff", "webp"
        }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
        extension(string text)
        {
            /// <summary>
            /// Gets the MIME type for a file extension string
            /// </summary>
            /// <returns>The MIME type or "application/octet-stream" if unknown</returns>
            public string ConvertToMimeType()
            {
                if (string.IsNullOrEmpty(text))
                {
                    return "application/octet-stream";
                }

                var normalizedExtension = text.ToLowerInvariant().TrimStart('.');

                return normalizedExtension switch
                {
                    "png" => "image/png",
                    "jpg" or "jpeg" => "image/jpeg",
                    "gif" => "image/gif",
                    "bmp" => "image/bmp",
                    "tiff" => "image/tiff",
                    "webp" => "image/webp",
                    "svg" => "image/svg+xml",
                    "pdf" => "application/pdf",
                    "doc" or "docx" => "application/msword",
                    "xls" or "xlsx" => "application/vnd.ms-excel",
                    "ppt" or "pptx" => "application/vnd.ms-powerpoint",
                    "zip" => "application/zip",
                    "json" => "application/json",
                    "xml" => "application/xml",
                    "txt" => "text/plain",
                    "html" or "htm" => "text/html",
                    "css" => "text/css",
                    "js" => "text/javascript",
                    _ => "application/octet-stream"
                };
            }

            /// <summary>
            /// Inserts spaces at camel-case boundaries and lowercases the character after each boundary
            /// </summary>
            /// <returns>The string with camel-case boundaries separated by spaces</returns>
            public string ToSentenceCase()
            {
                return Regex.Replace(text, "[a-z][A-Z]", m => m.Value[0] + " " + char.ToLower(m.Value[1]));
            }
        }

        extension(string? text)
        {
            /// <summary>
            /// Returns the original text or an alternative if the original is null or empty
            /// </summary>
            /// <param name="alternativeText">The text to return if original is null or empty</param>
            /// <returns>The original text or the alternative</returns>
            public string ShowIfNone(string alternativeText = "None")
            {
                return !string.IsNullOrEmpty(text) ? text : alternativeText;
            }

            /// <summary>
            /// Determines whether a file name has an allowed image extension
            /// </summary>
            /// <param name="additionalExtensions">Optional additional allowed extensions</param>
            /// <returns>True if the extension is allowed, otherwise false</returns>
            public bool HasCorrectExtension(params string[] additionalExtensions)
            {
                if (string.IsNullOrEmpty(text))
                {
                    return false;
                }

                var extension = Path.GetExtension(text).TrimStart('.');
                if (string.IsNullOrEmpty(extension))
                {
                    return false;
                }

                if (DefaultImageExtensions.Contains(extension))
                {
                    return true;
                }

                if (additionalExtensions is { Length: > 0 })
                {
                    ReadOnlySpan<char> extensionSpan = extension.AsSpan();
                    foreach (var ext in additionalExtensions)
                    {
                        if (!string.IsNullOrEmpty(ext) &&
                            ext.AsSpan().TrimStart('.').Equals(extensionSpan, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }

            /// <summary>
            /// Parses a date-picker string in yyyy/MM/dd format
            /// </summary>
            /// <param name="culture">Optional culture info (defaults to current culture)</param>
            /// <returns>A DateTime if successful, null otherwise</returns>
            public DateTime? ParseDateFromDateTimePicker(CultureInfo? culture = null)
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    return null;
                }

                // Try to parse with the expected format
                var dateFormat = "yyyy/MM/dd";
                if (DateTime.TryParseExact(text, dateFormat, culture ?? CultureInfo.CurrentCulture,
                        DateTimeStyles.None, out var result))
                {
                    return result;
                }

                // Fallback to manual parsing
                var elements = text.Split('/');
                if (elements.Length != 3 ||
                    !int.TryParse(elements[0], out int year) ||
                    !int.TryParse(elements[1], out int month) ||
                    !int.TryParse(elements[2], out int day))
                {
                    return null;
                }

                try
                {
                    return new DateTime(year, month, day);
                }
                catch (ArgumentOutOfRangeException)
                {
                    return null;
                }
            }

            /// <summary>
            /// Converts a string to title case and handles underscore- and camel-case text
            /// </summary>
            /// <param name="culture">Optional culture (defaults to current culture)</param>
            /// <returns>The transformed text in title case</returns>
            public string Titleize(CultureInfo? culture = null)
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }

                var actualCulture = culture ?? CultureInfo.CurrentCulture;

                // Special handling for strings with underscores
                if (text.Contains('_'))
                {
                    // Split by underscore
                    var parts = text.Split('_');

                    // Capitalize only the first part
                    if (parts.Length > 0)
                    {
                        parts[0] = actualCulture.TextInfo.ToTitleCase(parts[0].ToLower(actualCulture));
                    }

                    // Rejoin with underscores
                    return string.Join("_", parts);
                }

                // Detect mixed case (camelCase or PascalCase) by checking for a mix of upper and lower case letters
                bool hasMixedCase = text.Length > 1 &&
                                    text.Any(char.IsUpper) &&
                                    text.Any(char.IsLower);

                if (hasMixedCase)
                {
                    // First split the camel/pascal case
                    string splitText = SplitCamelCase(text);
                    // Then apply title case to the split text
                    return actualCulture.TextInfo.ToTitleCase(splitText.ToLower(actualCulture));
                }

                // For simple cases (all upper or all lower), just apply title case
                return actualCulture.TextInfo.ToTitleCase(text.ToLower(actualCulture));
            }

            /// <summary>
            /// Splits camel case text and converts to sentence case
            /// </summary>
            /// <returns>The transformed text with spaces between words</returns>
            public string SplitCamelCase()
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }

                // Improved regex that handles acronyms and numbers better
                return Regex.Replace(text,
                    "(?<!^)(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])",
                    " ");
            }

            /// <summary>
            /// Abbreviates a string at a word boundary and appends a truncation symbol so that the total length does not exceed <paramref name="maxLength"/>
            /// </summary>
            /// <param name="maxLength">The maximum total length of the returned string, including the abbreviation symbol</param>
            /// <param name="abbreviationSymbol">The symbol to append indicating truncation</param>
            /// <returns>The original string when it fits; otherwise, the abbreviated string with the symbol</returns>
            public string Abbreviate(int maxLength = 40, string abbreviationSymbol = "...")
            {
                if (string.IsNullOrEmpty(text) || maxLength <= 0)
                {
                    return string.Empty;
                }

                if (text.Length <= maxLength)
                {
                    return text;
                }

                abbreviationSymbol ??= string.Empty;

                int contentSpace = maxLength - abbreviationSymbol.Length;
                if (contentSpace <= 0)
                {
                    var fallback = abbreviationSymbol.TrimStart();
                    return fallback.Length <= maxLength ? fallback : SafeSliceLeft(fallback, maxLength);
                }

                // Split into words and build result within the available content space
                var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var result = new StringBuilder();

                foreach (var word in words)
                {
                    bool needsSpace = result.Length > 0;
                    int newLength = result.Length + (needsSpace ? 1 : 0) + word.Length;

                    if (newLength > contentSpace)
                    {
                        break;
                    }

                    if (needsSpace)
                    {
                        result.Append(' ');
                    }

                    result.Append(word);
                }

                if (result.Length == 0)
                {
                    var fallback = abbreviationSymbol.TrimStart();
                    return fallback.Length <= maxLength ? fallback : SafeSliceLeft(fallback, maxLength);
                }

                result.Append(abbreviationSymbol);
                return result.ToString();
            }

            /// <summary>
            /// Truncates a string and appends a suffix when the string exceeds <paramref name="maxLength"/> (in UTF-16 code units),
            /// ensuring the total length does not exceed <paramref name="maxLength"/> and never splitting Unicode grapheme clusters.
            /// </summary>
            /// <param name="maxLength">The maximum total length (in UTF-16 code units) of the returned string, including the suffix</param>
            /// <param name="suffix">The suffix to append when truncated</param>
            /// <returns>The original string when it fits; otherwise, the truncated string with the suffix</returns>
            public string Truncate(int maxLength, string suffix = "...")
            {
                if (string.IsNullOrEmpty(text) || maxLength <= 0)
                {
                    return string.Empty;
                }

                if (text.Length <= maxLength)
                {
                    return text;
                }

                suffix ??= string.Empty;

                if (suffix.Length >= maxLength)
                {
                    return SafeSliceLeft(suffix, maxLength);
                }

                int truncateLength = maxLength - suffix.Length;
                return SafeSliceLeft(text, truncateLength) + suffix;
            }

            /// <summary>
            /// Removes text that matches simple HTML tag patterns from a string.
            /// </summary>
            /// <remarks>
            /// This method uses a simple regular expression (<c>&lt;[^&gt;]*&gt;</c>) and is not a full HTML parser.
            /// It does not decode HTML entities, handle malformed or nested markup, or strip script/style contents.
            /// Do not use this method for HTML sanitization or XSS prevention; use a dedicated HTML sanitizer library instead.
            /// </remarks>
            /// <returns>Text with simple HTML tag patterns removed</returns>
            public string StripHtml()
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }

                return Regex.Replace(text, @"<[^>]*>", string.Empty);
            }

            /// <summary>
            /// Returns at most <paramref name="length"/> UTF-16 code units from the start of a string without splitting Unicode grapheme clusters.
            /// </summary>
            /// <param name="length">The maximum number of UTF-16 code units to return</param>
            /// <returns>The leftmost characters</returns>
            public string Left(int length)
            {
                if (string.IsNullOrEmpty(text) || length <= 0)
                {
                    return string.Empty;
                }

                return text.Length <= length ? text : SafeSliceLeft(text, length);
            }

            /// <summary>
            /// Returns at most <paramref name="length"/> UTF-16 code units from the end of a string without splitting Unicode grapheme clusters.
            /// </summary>
            /// <param name="length">The maximum number of UTF-16 code units to return</param>
            /// <returns>The rightmost characters</returns>
            public string Right(int length)
            {
                if (string.IsNullOrEmpty(text) || length <= 0)
                {
                    return string.Empty;
                }

                return text.Length <= length ? text : SafeSliceRight(text, length);
            }

            /// <summary>
            /// Capitalizes the first character of a string
            /// </summary>
            /// <param name="culture">Optional culture (defaults to current culture)</param>
            /// <returns>The string with the first character capitalized</returns>
            public string Capitalize(CultureInfo? culture = null)
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }

                var actualCulture = culture ?? CultureInfo.CurrentCulture;
                return char.ToUpper(text[0], actualCulture) + text[1..];
            }

            /// <summary>
            /// Reverses a string while preserving Unicode grapheme clusters (such as emoji and combining character sequences).
            /// </summary>
            /// <returns>The reversed string</returns>
            public string Reverse()
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }

                var elements = new List<string>();
                var enumerator = StringInfo.GetTextElementEnumerator(text);
                while (enumerator.MoveNext())
                {
                    elements.Add(enumerator.GetTextElement());
                }

                elements.Reverse();
                return string.Concat(elements);
            }

            /// <summary>
            /// Converts a string to a URL-friendly slug
            /// </summary>
            /// <returns>A lowercase, hyphenated slug suitable for URLs</returns>
            /// <example>
            /// <code>
            /// "Hello World!".ToSlug() // Returns "hello-world"
            /// "C# Programming 101".ToSlug() // Returns "c-programming-101"
            /// </code>
            /// </example>
            public string ToSlug()
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }

                // Convert to lowercase
                var slug = text.ToLowerInvariant();

                // Remove diacritics (accents)
                slug = RemoveDiacritics(slug);

                // Replace spaces and underscores with hyphens
                slug = Regex.Replace(slug, @"[\s_]+", "-");

                // Remove invalid characters (keep only letters, numbers, and hyphens)
                slug = Regex.Replace(slug, @"[^a-z0-9\-]", "");

                // Remove multiple consecutive hyphens
                slug = Regex.Replace(slug, @"-+", "-");

                // Trim hyphens from start and end
                slug = slug.Trim('-');

                return slug;
            }

            /// <summary>
            /// Removes all whitespace characters from a string
            /// </summary>
            /// <returns>The string with all whitespace removed</returns>
            /// <example>
            /// <code>
            /// "Hello World".RemoveWhitespace() // Returns "HelloWorld"
            /// "  spaces  everywhere  ".RemoveWhitespace() // Returns "spaceseverywhere"
            /// </code>
            /// </example>
            public string RemoveWhitespace()
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }

                return Regex.Replace(text, @"\s+", "");
            }
        }

        /// <summary>
        /// Slices from the start of <paramref name="text"/> up to <paramref name="maxUtf16Length"/> UTF-16 code units
        /// without splitting Unicode grapheme clusters or surrogate pairs.
        /// </summary>
        private static string SafeSliceLeft(string text, int maxUtf16Length)
        {
            if (maxUtf16Length <= 0 || text.Length == 0)
            {
                return string.Empty;
            }

            if (text.Length <= maxUtf16Length)
            {
                return text;
            }

            int[] elementStarts = StringInfo.ParseCombiningCharacters(text);
            int endIndex = 0;

            for (int i = 0; i < elementStarts.Length; i++)
            {
                int nextEnd = (i + 1 < elementStarts.Length) ? elementStarts[i + 1] : text.Length;
                if (nextEnd > maxUtf16Length)
                {
                    break;
                }

                endIndex = nextEnd;
            }

            return text[..endIndex];
        }

        /// <summary>
        /// Slices from the end of <paramref name="text"/> up to <paramref name="maxUtf16Length"/> UTF-16 code units
        /// without splitting Unicode grapheme clusters or surrogate pairs.
        /// </summary>
        private static string SafeSliceRight(string text, int maxUtf16Length)
        {
            if (maxUtf16Length <= 0 || text.Length == 0)
            {
                return string.Empty;
            }

            if (text.Length <= maxUtf16Length)
            {
                return text;
            }

            int[] elementStarts = StringInfo.ParseCombiningCharacters(text);
            int startIndex = text.Length;

            for (int i = elementStarts.Length - 1; i >= 0; i--)
            {
                int candidateStart = elementStarts[i];
                if (text.Length - candidateStart > maxUtf16Length)
                {
                    break;
                }

                startIndex = candidateStart;
            }

            return text[startIndex..];
        }

        /// <summary>
        /// Helper method to remove diacritics (accents) from characters
        /// </summary>
        private static string RemoveDiacritics(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var normalizedString = text.Normalize(NormalizationForm.FormD);
            var stringBuilder = new StringBuilder();

            foreach (var c in normalizedString)
            {
                var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != UnicodeCategory.NonSpacingMark)
                {
                    stringBuilder.Append(c);
                }
            }

            return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
