using EcommerceAnalytics.Application;

namespace EcommerceAnalytics.Application.Tests;

public sealed class FormattingTests
{
    [Fact]
    public void FormatsVietnameseMetrics()
    {
        Assert.Equal("272.564.346 VND", VietnameseMetricFormatter.Money(272564346m));
        Assert.Equal("770.770", VietnameseMetricFormatter.Count(770770));
        Assert.Equal("3,63%", VietnameseMetricFormatter.Percent(27948m / 770770m));
        Assert.Equal("—", VietnameseMetricFormatter.Percent(null));
    }
}
