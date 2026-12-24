using System;
using System.Globalization;
using Eventualist.Extensions.Strings;
using Xunit;

namespace Eventualist.Extensions.Tests.Unit.Strings
{
    public class StringExtensionTests
    {
        #region ShowIfNone Tests

        [Fact]
        public void TestShowIfNoneNotEmptyString()
        {
            var testString = "Wie, wie?";
            var processed = testString.ShowIfNone();
            Assert.Equal(testString, processed);
        }

        [Fact]
        public void TestShowIfNoneEmptyString()
        {
            var testString = "";
            var processed = testString.ShowIfNone();
            Assert.Equal("None", processed);
        }

        [Fact]
        public void TestShowIfNoneNotEmptyStringOtherNone()
        {
            var testString = "Wie, wie?";
            var processed = testString.ShowIfNone("Niets");
            Assert.Equal(testString, processed);
        }

        [Fact]
        public void TestShowIfNoneEmptyStringOtherNone()
        {
            var testString = "";
            var processed = testString.ShowIfNone("Niets");
            Assert.Equal("Niets", processed);
        }

        [Fact]
        public void TestShowIfNoneWithNullString()
        {
            var processed = ((string?)null).ShowIfNone("Default");
            Assert.Equal("Default", processed);
        }

        #endregion

        
        #region HasCorrectExtension Tests

        [Theory]
        [InlineData("picture.png", true)]
        [InlineData("picture.jpg", true)]
        [InlineData("picture.jpeg", true)]
        [InlineData("picture.gif", true)]
        [InlineData("picture.bmp", true)]
        [InlineData("picture.tiff", true)]
        [InlineData("picture.webp", true)]
        [InlineData("picture.mp3", false)]
        [InlineData("picture.doc", false)]
        [InlineData("picture", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void TestHasImageExtension(string? filename, bool expected)
        {
            Assert.Equal(expected, filename.HasCorrectExtension());
        }

        [Fact]
        public void TestHasImageExtension_WithAdditionalExtensions_IncludesCustomExtensions()
        {
            Assert.True("image.svg".HasCorrectExtension("svg"));
            Assert.True("image.custom".HasCorrectExtension("custom", "other"));
        }

        [Fact]
        public void TestHasImageExtension_WithCaseInsensitivity_WorksCorrectly()
        {
            Assert.True("image.PNG".HasCorrectExtension());
            Assert.True("image.Jpg".HasCorrectExtension());
        }

        #endregion

        #region ConvertToMimeType Tests

        [Theory]
        [InlineData(".png", "image/png")]
        [InlineData(".jpg", "image/jpeg")]
        [InlineData(".jpeg", "image/jpeg")]
        [InlineData(".gif", "image/gif")]
        [InlineData(".pdf", "application/pdf")]
        [InlineData(".doc", "application/msword")]
        [InlineData(".unknown", "application/octet-stream")]
        [InlineData("", "application/octet-stream")]
        public void TestGetMimeType(string extension, string expected)
        {
            Assert.Equal(expected, extension.ConvertToMimeType());
        }

        [Fact]
        public void TestGetMimeType_WithoutLeadingDot_WorksCorrectly()
        {
            Assert.Equal("image/png", "png".ConvertToMimeType());
            Assert.Equal("image/jpeg", "jpg".ConvertToMimeType());
        }

        [Fact]
        public void TestGetMimeType_WithMixedCase_WorksCorrectly()
        {
            Assert.Equal("image/png", "PNG".ConvertToMimeType());
            Assert.Equal("image/jpeg", "Jpg".ConvertToMimeType());
        }

        #endregion

        #region ParseDateFromDateTimePicker Tests

        [Fact]
        public void ParseCorrectDateFromDateTimePicker()
        {
            var result = "1968/07/19".ParseDateFromDateTimePicker();
            Assert.NotNull(result);
            Assert.Equal(19, result.Value.Day);
            Assert.Equal(7, result.Value.Month);
            Assert.Equal(1968, result.Value.Year);
        }

        [Theory]
        [InlineData("19/07")]
        [InlineData("not-a-date")]
        [InlineData("")]
        [InlineData(null)]
        public void ParseInvalidDate_ReturnsNull(string? dateString)
        {
            var result = dateString.ParseDateFromDateTimePicker();
            Assert.Null(result);
        }

        [Fact]
        public void ParseDateWithCulture_WorksCorrectly()
        {
            var frenchCulture = new CultureInfo("fr-FR");
            var result = "1968/07/19".ParseDateFromDateTimePicker(frenchCulture);
            Assert.NotNull(result);
            Assert.Equal(new DateTime(1968, 7, 19), result.Value);
        }

        #endregion

        #region Titleize Tests

        [Theory]
        [InlineData("hello world", "Hello World")]
        [InlineData("HELLO WORLD", "Hello World")]
        [InlineData("hello_world", "Hello_world")]
        [InlineData("helloWorld", "Hello World")]
        [InlineData("HelloWorld", "Hello World")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void TestTitleize(string? input, string expected)
        {
            Assert.Equal(expected, input.Titleize());
        }

        [Fact]
        public void TestTitleize_WithCulture_AppliesCultureSpecificRules()
        {
            var turkishCulture = new CultureInfo("tr-TR");
            // In Turkish, lowercase 'i' converts to uppercase 'İ' with a dot
            Assert.Equal("İnformation", "information".Titleize(turkishCulture));
        }

        #endregion

        #region SplitCamelCase Tests

        [Theory]
        [InlineData("HelloWorld", "Hello World")]
        [InlineData("helloWorld", "hello World")]
        [InlineData("ABCTest", "ABC Test")]
        [InlineData("HTML5Test", "HTML5 Test")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void TestSplitCamelCase(string? input, string expected)
        {
            Assert.Equal(expected, input.SplitCamelCase());
        }

        #endregion

        #region Abbreviate Tests

        [Theory]
        [InlineData("This is a short string", 30, "This is a short string")]
        [InlineData("This is a very long string that should be abbreviated", 20, "This is a very...")]
        [InlineData("NoSpaces", 3, "...")]
        [InlineData("", 10, "")]
        [InlineData(null, 10, "")]
        public void TestAbbreviate(string? input, int maxLength, string expected)
        {
            Assert.Equal(expected, input.Abbreviate(maxLength));
        }

        [Fact]
        public void TestAbbreviate_WithCustomSymbol_UsesCustomSymbol()
        {
            Assert.Equal("This is [more]", "This is a long text".Abbreviate(14, " [more]"));
            Assert.Equal("[more]", "This is a long text".Abbreviate(10, " [more]"));
        }

        [Fact]
        public void TestAbbreviate_WhenMaxLengthShorterThanSymbol_NeverExceedsMaxLength()
        {
            Assert.Equal("..", "Hello World".Abbreviate(2, "..."));
            Assert.Equal("[mor", "Hello World".Abbreviate(4, " [more]"));
        }

        [Fact]
        public void TestAbbreviate_WithNegativeLength_ReturnsEmptyString()
        {
            Assert.Equal("", "Hello World".Abbreviate(-5));
        }

        #endregion

        #region Truncate Tests

        [Theory]
        [InlineData("Hello World", 5, "He...")]
        [InlineData("Hello", 10, "Hello")]
        [InlineData("", 5, "")]
        [InlineData(null, 5, "")]
        public void TestTruncate(string? input, int maxLength, string expected)
        {
            Assert.Equal(expected, input.Truncate(maxLength));
        }

        [Fact]
        public void TestTruncate_WithCustomSuffix_UsesCustomSuffix()
        {
            Assert.Equal("He[more]", "Hello World".Truncate(8, "[more]"));
        }

        [Fact]
        public void TestTruncate_WhenMaxLengthShorterThanSuffix_NeverExceedsMaxLength()
        {
            Assert.Equal("..", "Hello World".Truncate(2, "..."));
            Assert.Equal("[mor", "Hello World".Truncate(4, "[more]"));
        }

        [Fact]
        public void TestTruncate_WithUnicodeGraphemes_NeverSplitsSurrogatePairsOrCombiningSequences()
        {
            Assert.Equal("A", "A😀B".Truncate(2, ""));
            Assert.Equal("A😀", "A😀B".Truncate(3, ""));
            Assert.Equal("A...", "A😀BCDE".Truncate(5, "..."));
            Assert.Equal("A😀...", "A😀BCDE".Truncate(6, "..."));
            Assert.Equal("", "e\u0301a".Truncate(1, ""));
            Assert.Equal("e\u0301", "e\u0301a".Truncate(2, ""));
        }

        [Fact]
        public void TestLeftAndRight_WithUnicodeGraphemes_NeverSplitsSurrogatePairsOrCombiningSequences()
        {
            Assert.Equal("A", "A😀B".Left(2));
            Assert.Equal("A😀", "A😀B".Left(3));
            Assert.Equal("B", "A😀B".Right(2));
            Assert.Equal("😀B", "A😀B".Right(3));
            Assert.Equal("", "e\u0301a".Left(1));
            Assert.Equal("a", "e\u0301a".Right(1));
            Assert.Equal("e\u0301a", "e\u0301a".Right(3));
        }

        [Fact]
        public void TestTruncate_WithNegativeLength_ReturnsEmptyString()
        {
            Assert.Equal("", "Hello World".Truncate(-5));
        }

        #endregion

        #region StripHtml Tests

        [Theory]
        [InlineData("<p>Hello World</p>", "Hello World")]
        [InlineData("<strong>Bold</strong> and <em>italic</em>", "Bold and italic")]
        [InlineData("<div><p>Nested <span>tags</span></p></div>", "Nested tags")]
        [InlineData("No HTML", "No HTML")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void TestStripHtml(string? input, string expected)
        {
            Assert.Equal(expected, input.StripHtml());
        }

        #endregion

        #region Left Tests

        [Theory]
        [InlineData("Hello World", 5, "Hello")]
        [InlineData("Hello", 10, "Hello")]
        [InlineData("", 5, "")]
        [InlineData(null, 5, "")]
        public void TestLeft(string? input, int length, string expected)
        {
            Assert.Equal(expected, input.Left(length));
        }

        [Fact]
        public void TestLeft_WithNegativeLength_ReturnsEmptyString()
        {
            Assert.Equal("", "Hello World".Left(-5));
        }

        #endregion

        #region Right Tests

        [Theory]
        [InlineData("Hello World", 5, "World")]
        [InlineData("Hello", 10, "Hello")]
        [InlineData("", 5, "")]
        [InlineData(null, 5, "")]
        public void TestRight(string? input, int length, string expected)
        {
            Assert.Equal(expected, input.Right(length));
        }

        [Fact]
        public void TestRight_WithNegativeLength_ReturnsEmptyString()
        {
            Assert.Equal("", "Hello World".Right(-5));
        }

        #endregion

        #region Capitalize Tests

        [Theory]
        [InlineData("hello", "Hello")]
        [InlineData("Hello", "Hello")]
        [InlineData("h", "H")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void TestCapitalize(string? input, string expected)
        {
            Assert.Equal(expected, input.Capitalize());
        }

        [Fact]
        public void TestCapitalize_WithCulture_AppliesCultureSpecificRules()
        {
            var turkishCulture = new CultureInfo("tr-TR");
            // In Turkish, lowercase 'i' converts to uppercase 'İ' with a dot
            Assert.Equal("İnformation", "information".Capitalize(turkishCulture));
        }

        #endregion

        #region Reverse Tests

        [Theory]
        [InlineData("Hello", "olleH")]
        [InlineData("12345", "54321")]
        [InlineData("e\u0301a", "ae\u0301")]
        [InlineData("👍🏽a", "a👍🏽")]
        [InlineData("👨‍👩‍👧‍👦!", "!👨‍👩‍👧‍👦")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void TestReverse(string? input, string expected)
        {
            Assert.Equal(expected, input.Reverse());
        }

        #endregion

        #region ToSlug Tests

        [Theory]
        [InlineData("Hello World", "hello-world")]
        [InlineData("C# Programming 101", "c-programming-101")]
        [InlineData("Hello World!", "hello-world")]
        [InlineData("café résumé", "cafe-resume")]
        [InlineData("multiple   spaces", "multiple-spaces")]
        [InlineData("under_score_test", "under-score-test")]
        [InlineData("---leading-trailing---", "leading-trailing")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void TestToSlug(string? input, string expected)
        {
            Assert.Equal(expected, input.ToSlug());
        }

        [Fact]
        public void ToSlug_WithSpecialCharacters_RemovesThem()
        {
            // Special characters between words should be removed, but spaces create hyphens
            Assert.Equal("hello-world", "Hello World#!".ToSlug());
            // Without spaces, just removes special chars
            Assert.Equal("helloworld", "Hello@World".ToSlug());
        }

        [Fact]
        public void ToSlug_WithMixedCase_ConvertsToLowercase()
        {
            Assert.Equal("hello-world", "HeLLo WoRLd".ToSlug());
        }

        #endregion

        #region RemoveWhitespace Tests

        [Theory]
        [InlineData("Hello World", "HelloWorld")]
        [InlineData("  spaces  everywhere  ", "spaceseverywhere")]
        [InlineData("tab\there", "tabhere")]
        [InlineData("new\nline", "newline")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void TestRemoveWhitespace(string? input, string expected)
        {
            Assert.Equal(expected, input.RemoveWhitespace());
        }

        [Fact]
        public void RemoveWhitespace_WithMultipleWhitespaceTypes_RemovesAll()
        {
            var input = "Hello \t\r\n World";
            Assert.Equal("HelloWorld", input.RemoveWhitespace());
        }

        #endregion

        #region Length Contract Property-Based Tests

        [Fact]
        public void LengthLimitingMethods_NeverExceedMaxLength_AcrossDiverseInputs()
        {
            var inputs = new string?[]
            {
                null,
                "",
                "a",
                "Hello",
                "Hello World",
                "This is a long text with multiple words to test boundaries",
                "Supercalifragilisticexpialidocious",
                "   leading and   multiple   spaces   ",
                "One Two Three Four Five Six Seven Eight Nine Ten"
            };

            var suffixes = new[]
            {
                "",
                ".",
                "...",
                "[more]",
                " [more]",
                " (continued...)"
            };

            var lengths = new[] { -10, -1, 0, 1, 2, 3, 4, 5, 8, 10, 14, 20, 50, 100 };

            foreach (var input in inputs)
            {
                foreach (var maxLength in lengths)
                {
                    var expectedLimit = Math.Max(0, maxLength);

                    var leftResult = input.Left(maxLength);
                    Assert.True(leftResult.Length <= expectedLimit,
                        $"Left({maxLength}) returned length {leftResult.Length} for \"{input}\"");

                    var rightResult = input.Right(maxLength);
                    Assert.True(rightResult.Length <= expectedLimit,
                        $"Right({maxLength}) returned length {rightResult.Length} for \"{input}\"");

                    if (input != null && maxLength >= 0)
                    {
                        Assert.StartsWith(leftResult, input);
                        Assert.EndsWith(rightResult, input);
                    }

                    foreach (var suffix in suffixes)
                    {
                        var truncateResult = input.Truncate(maxLength, suffix);
                        Assert.True(truncateResult.Length <= expectedLimit,
                            $"Truncate({maxLength}, \"{suffix}\") returned \"{truncateResult}\" (length {truncateResult.Length}) for \"{input}\"");

                        var abbreviateResult = input.Abbreviate(maxLength, suffix);
                        Assert.True(abbreviateResult.Length <= expectedLimit,
                            $"Abbreviate({maxLength}, \"{suffix}\") returned \"{abbreviateResult}\" (length {abbreviateResult.Length}) for \"{input}\"");

                        if (input != null && input.Length <= maxLength && maxLength >= 0)
                        {
                            Assert.Equal(input, truncateResult);
                            Assert.Equal(input, abbreviateResult);
                            Assert.Equal(input, leftResult);
                            Assert.Equal(input, rightResult);
                        }
                    }
                }
            }
        }

        [Fact]
        public void LengthLimitingMethods_NeverExceedMaxLength_ForRandomizedInputs()
        {
            var random = new Random(42);
            const string alphabet = "abcdefghijklmnopqrstuvwxyz     ";

            string GenerateRandomString(int length)
            {
                var chars = new char[length];
                for (int i = 0; i < length; i++)
                {
                    chars[i] = alphabet[random.Next(alphabet.Length)];
                }
                return new string(chars);
            }

            var suffixes = new[] { "", "...", "[more]", " [more]", ">>>" };

            for (int trial = 0; trial < 200; trial++)
            {
                var input = GenerateRandomString(random.Next(0, 80));
                var maxLength = random.Next(-5, 90);
                var suffix = suffixes[random.Next(suffixes.Length)];
                var expectedLimit = Math.Max(0, maxLength);

                var truncateResult = input.Truncate(maxLength, suffix);
                Assert.True(truncateResult.Length <= expectedLimit);

                var abbreviateResult = input.Abbreviate(maxLength, suffix);
                Assert.True(abbreviateResult.Length <= expectedLimit);

                var leftResult = input.Left(maxLength);
                Assert.True(leftResult.Length <= expectedLimit);

                var rightResult = input.Right(maxLength);
                Assert.True(rightResult.Length <= expectedLimit);
            }
        }

        #endregion
    }
}
