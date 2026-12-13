using System.Text.RegularExpressions;

namespace Mams.Core.Helpers;

/// <summary>
/// Clean display formatting helpers for PascalCase constants and status badges.
/// </summary>
public static partial class FormatHelper
{
    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex PascalBoundaryRegex();

    public static string SplitPascal(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return PascalBoundaryRegex().Replace(value.Replace('_', ' ').Replace('.', ' ').Trim(), " $1");
    }
}
