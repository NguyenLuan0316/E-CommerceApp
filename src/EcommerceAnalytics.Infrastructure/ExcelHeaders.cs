using System.Text.RegularExpressions;

namespace EcommerceAnalytics.Infrastructure;

public static partial class ExcelHeaders
{
    public const string ProductCode = "Mã sản phẩm";
    public const string ProductName = "Sản phẩm";
    public const string VariantCode = "Mã phân loại hàng";
    public const string Revenue = "Doanh số (Đơn đã đặt) (VND)";
    public const string Views = "Lượt xem sản phẩm";
    public const string Clicks = "Lượt nhấp vào sản phẩm";
    public const string Ctr = "CTR";
    public const string Conversion = "Tỷ lệ chuyển đổi đơn (Đơn đã đặt)";
    public const string Orders = "Đơn hàng đã đặt";

    private static readonly Dictionary<string, string[]> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        [ProductCode] = [ProductCode, "Mã SP", "Product ID"],
        [ProductName] = [ProductName, "Tên sản phẩm", "Product Name"],
        [VariantCode] = [VariantCode, "Mã phân loại", "Variation ID"],
        [Revenue] = [Revenue, "Doanh số đơn đã đặt (VND)"],
        [Views] = [Views, "Product Views"],
        [Clicks] = [Clicks, "Product Clicks"],
        [Ctr] = [Ctr],
        [Conversion] = [Conversion],
        [Orders] = [Orders, "Đơn đã đặt"]
    };

    public static IReadOnlyList<string> Required => [ProductCode, ProductName, VariantCode, Revenue, Views, Clicks, Ctr, Conversion, Orders];

    public static string Normalize(string value) => MultiSpaceRegex().Replace(value.Trim(), " ").ToLowerInvariant();

    public static Dictionary<string, int> Map(IEnumerable<string> originalHeaders)
    {
        var normalizedHeaders = originalHeaders.Select((x, i) => (Value: Normalize(x), Index: i)).ToList();
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in Aliases)
        {
            var normalizedAliases = pair.Value.Select(Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var found = normalizedHeaders.FirstOrDefault(x => normalizedAliases.Contains(x.Value));
            if (found.Value is not null) result[pair.Key] = found.Index;
        }
        return result;
    }

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex MultiSpaceRegex();
}
