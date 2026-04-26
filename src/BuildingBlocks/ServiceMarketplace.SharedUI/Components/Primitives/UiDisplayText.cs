using System.Globalization;
using System.Text.RegularExpressions;

namespace ServiceMarketplace.SharedUI.Components.Primitives;

internal static partial class UiDisplayText
{
    public static string Humanize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Trim()
            .Replace("_", " ", StringComparison.Ordinal)
            .Replace("-", " ", StringComparison.Ordinal);

        normalized = CamelCaseBoundaryRegex().Replace(normalized, "$1 $2");

        var words = normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select((word, index) => index == 0
                ? NormalizeFirstWord(word)
                : NormalizeSecondaryWord(word));

        return string.Join(' ', words);
    }

    private static string NormalizeFirstWord(string word)
    {
        var lower = word.ToLowerInvariant();
        return char.ToUpper(lower[0], CultureInfo.InvariantCulture) + lower[1..];
    }

    private static string NormalizeSecondaryWord(string word) => word.ToLowerInvariant();

    [GeneratedRegex("([a-z0-9])([A-Z])", RegexOptions.Compiled)]
    private static partial Regex CamelCaseBoundaryRegex();
}
