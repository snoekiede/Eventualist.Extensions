# Eventualist.Extensions

[![.NET](https://img.shields.io/badge/.NET-8.0%20%7C%209.0%20%7C%2010.0%20%7C%2011.0-512BD4)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

A lightweight, zero-dependency .NET extension library focused on practical utilities that go beyond the BCL: single-flight memoization with expiration, a thread-safe default-value dictionary, nullable-aware collection helpers, Unicode-safe string utilities, localizable relative time formatting, and `DateTime` validation.

## Installation

```bash
dotnet add package Eventualist.Extensions
```

Or in your `.csproj`:

```xml
<PackageReference Include="Eventualist.Extensions" Version="6.0.0" />
```

## Compatibility

- **Target Frameworks**: `.NET 8.0` (`net8.0`), `.NET 9.0` (`net9.0`), `.NET 10.0` (`net10.0`), `.NET 11.0` (`net11.0`)
- **Nullable Reference Types**: Fully enabled (`<Nullable>enable</Nullable>`)
- **Dependencies**: None (BCL only)
- **License**: MIT

---

## Highlights & Core Features

### 1. Thread-Safe Memoization & Function Composition
`Eventualist.Extensions.Functions`

- **`Memoize()`** (0–6 parameters) — Single-flight thread-safe caching using `Lazy<T>` (`ExecutionAndPublication`). Transient exceptions are **not** cached by default (`cacheExceptions: false`) so subsequent calls retry automatically; opt in with `cacheExceptions: true` when desired.
- **`MemoizeWithExpiration()`** — Time-limited single-flight memoization that prevents cache stampedes when an entry expires, supports deterministic testing via `TimeProvider`, sweeps expired entries, and supports bounded memory via `maxCacheSize` (approximate LRU eviction). Best suited for small-to-moderate caches (up to a few thousand entries); for very large high-churn caches, use a dedicated cache such as `MemoryCache`.
- **`Compose()`** — Chains two functions (`first.Compose(second)`).

```csharp
using Eventualist.Extensions.Functions;

// Thread-safe memoization (transient failures are not cached by default)
Func<string, int> expensive = key => Compute(key);
var memoized = expensive.Memoize(StringComparer.OrdinalIgnoreCase);

// Expiring, bounded, stampede-safe memoization with TimeProvider support
var cached = expensive.MemoizeWithExpiration(
    expiration: TimeSpan.FromMinutes(5),
    maxCacheSize: 500,
    comparer: StringComparer.OrdinalIgnoreCase,
    timeProvider: TimeProvider.System);

// Function composition
Func<int, int> addFive = x => x + 5;
var pipeline = addFive.Compose(x => $"Result: {x}");
```

> **Note on asynchronous delegates (`Task<T>`):** `Memoize()` and `MemoizeWithExpiration()` cache the returned `Task<T>` synchronously. A faulted or canceled task will remain cached (until expiration) even when `cacheExceptions` is `false`, because the synchronous factory returned the task without throwing, and expiration starts when the task is returned rather than when it completes. Do not memoize `ValueTask<T>`, as it must not be awaited multiple times.

### 2. Thread-Safe Default-Value Dictionary
`Eventualist.Extensions.Collections`

- **`ExtendedDictionary<TKey, TValue>`** — Built via composition over `ConcurrentDictionary<TKey, TValue>` and implementing `IDictionary<TKey, TValue>` and `IReadOnlyDictionary<TKey, TValue>`. The concrete indexer (`dict[key]` annotated with `[MaybeNull]` and `dict[key, fallback]`) returns default values on missing keys, while `IDictionary`/`IReadOnlyDictionary` interface access follows the standard .NET contract (`KeyNotFoundException`). Includes thread-safe `GetOrAdd`, `TryAdd`, `TryUpdate`, `TryRemove`, and `AddOrUpdate`.

```csharp
using Eventualist.Extensions.Collections;

var scores = new ExtendedDictionary<string, int>(StringComparer.OrdinalIgnoreCase)
{
    ["Alice"] = 10
};

int alice = scores["alice"];          // 10
int missing = scores["Bob"];          // 0 (no KeyNotFoundException)
int fallback = scores["Bob", -1];     // -1
int added = scores.GetOrAdd("Bob", _ => 5); // Thread-safe atomic add
```

### 3. Nullable-Aware & Allocation-Conscious Collection Extensions
`Eventualist.Extensions.Collections`

- **`WhereNotNull()`** — Dedicated overloads for both nullable reference types (`IEnumerable<T?>` → `IEnumerable<T>`) and nullable value types (`IEnumerable<T?>` → `IEnumerable<T>`), communicating non-nullability cleanly to the C# compiler.
- **`ContainsAll()`** — Supports custom `IEqualityComparer<T>`, reuses an existing `HashSet<T>` when comparers match, and short-circuits early without copying the source sequence.
- **`CreateOrderedString()`** — Orders a sequence by key and joins formatted elements.

```csharp
using Eventualist.Extensions.Collections;

IEnumerable<string?> rawNames = ["Alice", null, "Bob"];
IEnumerable<string> validNames = rawNames.WhereNotNull(); // Non-nullable IEnumerable<string>

IEnumerable<int?> rawIds = [1, null, 2];
IEnumerable<int> validIds = rawIds.WhereNotNull();        // Unwrapped IEnumerable<int>

var tags = new[] { "CSharp", "DotNet", "NuGet" };
bool hasTags = tags.ContainsAll(["csharp", "nuget"], StringComparer.OrdinalIgnoreCase); // true
```

### 4. Unicode-Safe & Contract-Enforced String Extensions
`Eventualist.Extensions.Strings`

- **`Truncate(maxLength, suffix)`** & **`Abbreviate(maxLength, symbol)`** — Guaranteed never to exceed `maxLength` (in UTF-16 code units, including suffix/symbol) and never split Unicode grapheme clusters or surrogate pairs; `Abbreviate` also respects word boundaries.
- **`Reverse()`** — Reverses Unicode grapheme clusters intact (handles emoji, skin-tone modifiers, ZWJ sequences, and combining accents).
- **`ToSlug()`** — Strips diacritics and produces URL-friendly slugs (`"café résumé"` → `"cafe-resume"`).
- **`Titleize()`**, **`SplitCamelCase()`**, **`ToSentenceCase()`**, **`Capitalize()`** — Culture-aware casing and word splitting.
- **`Left()`**, **`Right()`** (UTF-16 max length without splitting grapheme clusters), **`RemoveWhitespace()`**, **`ShowIfNone()`**, **`HasCorrectExtension()`** (zero-allocation default image check), **`ConvertToMimeType()`**, **`ParseDateFromDateTimePicker()`**, and **`StripHtml()`** *(note: regex-based; not for HTML sanitization or XSS prevention)*.

```csharp
using Eventualist.Extensions.Strings;

"Hello World".Truncate(8, "[more]");           // "He[more]" (max 8 chars)
"This is a long text".Abbreviate(14, " [more]"); // "This is [more]" (word boundary, max 14 chars)
"👨‍👩‍👧‍👦!".Reverse();                             // "!👨‍👩‍👧‍👦"
"C# Programming 101".ToSlug();                 // "c-programming-101"
"HTTPSConnection".SplitCamelCase();            // "HTTPS Connection"
```

### 5. DateTime Utilities, Localizable Relative Time & Validation
`Eventualist.Extensions.Datetimes` · `Eventualist.Extensions.Attributes`

- **`ToRelativeTime()`** — Supports custom localization via `RelativeTimeLabels`, deterministic testing via `TimeProvider`, and explicit UTC/Local handling.
- **`AddBusinessDays()`**, **`IsWeekend()`**, **`Age()`**, **`StartOfDay()`** / **`EndOfDay()`**, **`StartOfWeek()`** / **`EndOfWeek()`**, **`StartOfMonth()`** / **`EndOfMonth()`** (preserving `DateTime.Kind`).
- **`[MustComeBefore("EndDate")]`** — DataAnnotations validation attribute supporting both `DateTime` and `DateTime?` properties.

```csharp
using Eventualist.Extensions.Attributes;
using Eventualist.Extensions.Datetimes;

var dutch = new RelativeTimeLabels(
    JustNow: "zojuist",
    Hour: "uur",
    Hours: "uur",
    PastFormat: "{0} geleden",
    FutureFormat: "over {0}");

DateTime.UtcNow.AddHours(-2).ToRelativeTime(labels: dutch); // "2 uur geleden"

public class Booking
{
    [MustComeBefore(nameof(CheckOut))]
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
}
```

### 6. Ergonomic Guard, Boolean & Numeric Helpers
`Eventualist.Extensions.Objects` · `Eventualist.Extensions.Booleans` · `Eventualist.Extensions.Numerics`

- **`ThrowIfNull()`** — Infers `T` directly from the receiver (`extension<T>(T? value) where T : class`), automatically captures the argument expression via `CallerArgumentExpression`, and guarantees a non-null `T` return value for fluent chaining.
- **`AddNot()`** & **`ToYesOrNo()`** — Concise string formatting for `bool` and `bool?`.
- **`ToOrdinal()`** (`21.ToOrdinal()` → `"21st"`), **`IsBetween()`**, and **`IsOdd()`**.

```csharp
using Eventualist.Extensions.Booleans;
using Eventualist.Extensions.Numerics;
using Eventualist.Extensions.Objects;

string? name = GetName();
string upper = name.ThrowIfNull().ToUpperInvariant();

false.AddNot("implemented"); // "not implemented"
21.ToOrdinal();              // "21st"
```

---

## Migrating from 5.x to 6.0

Version 6.0 introduces .NET 11 support, full nullable reference type analysis (`<Nullable>enable</Nullable>`), and several breaking changes to improve correctness and ergonomics:

- **`ExtendedDictionary<TKey, TValue>` uses composition**: No longer inherits from `Dictionary<TKey, TValue>`. It now wraps `ConcurrentDictionary<TKey, TValue>` and implements `IDictionary<TKey, TValue>` and `IReadOnlyDictionary<TKey, TValue>`. Update any code that typed variables or parameters as `Dictionary<TKey, TValue>` to use `IDictionary<TKey, TValue>`, `IReadOnlyDictionary<TKey, TValue>`, or `ExtendedDictionary<TKey, TValue>`.
- **`ExtendedDictionary` indexer contracts**: The concrete `dict[key]` indexer still returns `default` for missing keys and is now annotated with `[MaybeNull]` (which may introduce nullable warnings for non-nullable reference types). Accessing the dictionary through `IDictionary<TKey, TValue>` or `IReadOnlyDictionary<TKey, TValue>` now follows the standard .NET contract and throws `KeyNotFoundException` for missing keys.
- **Generic type inference on `ObjectExtensions`**: `ThrowIfNull()`, `IsNull()`, and `IsNotNull()` now infer `T` from the receiver (`extension<T>(T? value) where T : class`) instead of taking a method-level `<T>` parameter. Remove explicit type arguments (e.g., change `value.ThrowIfNull<string>()` to `value.ThrowIfNull()`). `ThrowIfNull()` no longer uses an `as T` cast and can never return `null`.
- **Exception caching defaults in `Memoize()` / `MemoizeWithExpiration()`**: Exceptions are **not** cached by default (`cacheExceptions: false`) so transient failures retry on subsequent calls. Pass `cacheExceptions: true` if you want the previous `Lazy<T>` exception-caching behavior.
- **Obsolete extension methods**: `IsEmpty()`, `IsNotEmpty()`, `Divide()`, `IsNull()`, `IsNotNull()`, `Clamp()`, `IsEven()`, and `ExtendedDictionary.GetValueOrDefault()` are marked `[Obsolete]` in favor of built-in .NET/C# alternatives (see the table below).
- **Revised string length contracts**: `Truncate()`, `Abbreviate()`, `Left()`, and `Right()` strictly guarantee that the returned string never exceeds `Math.Max(0, maxLength)` (in UTF-16 code units, including any suffix/symbol) and never split Unicode grapheme clusters or surrogate pairs. Hardcoded special cases (such as the bracketed-suffix `+1` adjustment in `Truncate`, where `"Hello World".Truncate(8, "[more]")` previously returned 9 characters) have been removed.

---

## Obsolete Methods

The following methods are marked `[Obsolete]` in favor of built-in .NET/C# language and BCL features:

| Obsolete Method | Recommended Replacement |
|---|---|
| `IsEmpty()` | `!collection.Any()` |
| `IsNotEmpty()` | `collection.Any()` |
| `Divide()` | `Enumerable.Chunk()` |
| `IsNull()` | `value is null` |
| `IsNotNull()` | `value is not null` |
| `Clamp()` | `Math.Clamp()` |
| `IsEven()` | `int.IsEvenInteger()` / `long.IsEvenInteger()` |
| `ExtendedDictionary.GetValueOrDefault()` | `CollectionExtensions.GetValueOrDefault()` (`System.Collections.Generic`) |

---

## Building and Testing

The GitHub Actions workflow (`.github/workflows/dotnet.yml`) builds and tests the solution across `.NET 8.0`, `.NET 9.0`, `.NET 10.0`, and `.NET 11.0`.

```bash
dotnet restore
dotnet build -c Release
dotnet test -c Release
dotnet pack -c Release
```

## Contributing & Security

- See [CONTRIBUTING.md](https://github.com/snoekiede/Eventualist.Extensions/blob/main/CONTRIBUTING.md) for contribution guidelines.
- See [SECURITY.md](https://github.com/snoekiede/Eventualist.Extensions/blob/main/SECURITY.md) for reporting vulnerabilities. **Do not** report security issues via public GitHub issues—email `snoekiede@gmail.com` instead.

## Disclaimer

This library is developed primarily for personal projects and shared publicly under the MIT License. It is provided "as is", without warranty of any kind. Please test thoroughly and pin versions for production use.

## Author & License

**Iede Snoek**  
Email: snoekiede@gmail.com

Licensed under the [MIT License](https://github.com/snoekiede/Eventualist.Extensions/blob/main/LICENSE).  
Copyright (c) 2022-2026 Iede Snoek
