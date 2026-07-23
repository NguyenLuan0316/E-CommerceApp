using System.Globalization;
using System.Text.RegularExpressions;

namespace EcommerceAnalytics.Infrastructure;

public static partial class ExcelValueParser
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static string? Identifier(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) || text == "-" ? null : text;
    }

    public static decimal? Vnd(string? value)
    {
        var text = NullToken(value);
        if (text is null) return null;
        var negative = text.Contains('-', StringComparison.Ordinal);
        var digits = NonDigitRegex().Replace(text, string.Empty);
        if (digits.Length == 0 || !decimal.TryParse(digits, NumberStyles.None, Invariant, out var result))
            throw new FormatException($"Giá trị tiền không hợp lệ: '{value}'.");
        return negative ? -result : result;
    }

    public static long? Integer(string? value)
    {
        var text = NullToken(value);
        if (text is null) return null;
        var normalized = text.Replace(".", string.Empty, StringComparison.Ordinal).Replace(",", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal);
        if (!long.TryParse(normalized, NumberStyles.Integer, Invariant, out var result))
            throw new FormatException($"Giá trị số nguyên không hợp lệ: '{value}'.");
        return result;
    }

    public static decimal? Percentage(string? value)
    {
        var text = NullToken(value);
        if (text is null) return null;
        var hasPercent = text.Contains('%', StringComparison.Ordinal);
        var normalized = text.Replace("%", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal).Replace(',', '.');
        if (!decimal.TryParse(normalized, NumberStyles.Number, Invariant, out var result))
            throw new FormatException($"Giá trị phần trăm không hợp lệ: '{value}'.");
        return hasPercent ? result / 100m : result;
    }

    private static string? NullToken(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) || text == "-" ? null : text;
    }

    [GeneratedRegex("[^0-9]", RegexOptions.CultureInvariant)]
    private static partial Regex NonDigitRegex();
}
