// FormatTextHelper.cs

using System.Globalization;

namespace Mams.Core.Helpers;

/// <summary>
/// Helper methods for formatting and normalizing text.
/// </summary>
public static class FormatTextHelper
{
    public static string ToTitleCase(string? input) =>
             string.IsNullOrWhiteSpace(input)
                   ? string.Empty
                   : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(input
                                                                        .Replace("-", " ")
                                                                        .Replace("_", " ")
                                                                        .Replace(".", " "))
                                                                        .Trim();


    public static string? ToTitleCaseOptional(string? input) =>
             string.IsNullOrWhiteSpace(input)
                   ? null
                   : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(input
                                                                        .Replace("-", " ")
                                                                        .Replace("_", " ")
                                                                        .Replace(".", " "))
                                                                        .Trim();
    // Normalize required string before saving to database
    // (e.g., trim and convert to lower case)
    // input never null or empty
    public static string NormalizeRequired(string? input)
        => string.IsNullOrWhiteSpace(input)
                ? string.Empty
                : input.Trim().ToLowerInvariant();

    // Normalize optinal string before saving to database
    // (e.g., trim and convert to lower case)
    // input maybe null or empty
    public static string? NormalizeOptional(string? input)
        => string.IsNullOrWhiteSpace(input)
                ? null
                : input.Trim().ToLowerInvariant();

    // Capatalize required string
    // input never null or empty
    public static string AllCapsRequired(string? input) =>
       string.IsNullOrWhiteSpace(input)
               ? string.Empty
               : input.Trim().ToUpperInvariant();


    // Capatalize optinal string
    // input never null or empty
    public static string? AllCapsOptional(string? input)
       => string.IsNullOrWhiteSpace(input)
               ? null
               : input.Trim().ToUpperInvariant();
}