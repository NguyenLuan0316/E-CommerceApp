using System.Globalization;

namespace EcommerceAnalytics.Application;

public static class VietnameseMetricFormatter
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("vi-VN");
    public static string Money(decimal value) => $"{value.ToString("N0", Culture)} VND";
    public static string Count(long value) => value.ToString("N0", Culture);
    public static string Percent(decimal? value) => value is null ? "—" : value.Value.ToString("P2", Culture);
}
