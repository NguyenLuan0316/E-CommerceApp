using EcommerceAnalytics.Domain;

namespace EcommerceAnalytics.Domain.Tests;

public sealed class KpiCalculatorTests
{
    [Fact]
    public void Aggregate_RecalculatesWeightedRatios_AndDoesNotTurnMissingIntoZero()
    {
        var rows = new[]
        {
            new ProductMetric(Guid.NewGuid(), "001", "A", 100m, 10, 3, 1),
            new ProductMetric(Guid.NewGuid(), "002", "B", 200m, 30, 5, 2),
            new ProductMetric(Guid.NewGuid(), "003", "C", null, null, null, null, false)
        };

        var result = KpiCalculator.Aggregate(rows);

        Assert.Equal(300m, result.RevenueOrdered);
        Assert.Equal(40, result.ProductViews);
        Assert.Equal(8, result.ProductClicks);
        Assert.Equal(0.2m, result.Ctr);
        Assert.Equal(3, result.OrdersPlaced);
        Assert.Equal(0.375m, result.OrderConversion);
        Assert.Equal(1, result.MissingProductCount);
    }

    [Fact]
    public void Aggregate_ReturnsNullRatios_WhenDenominatorIsZero()
    {
        var result = KpiCalculator.Aggregate([new ProductMetric(Guid.NewGuid(), "1", "A", 0m, 0, 0, 0)]);
        Assert.Null(result.Ctr);
        Assert.Null(result.OrderConversion);
    }

    [Fact]
    public void MetricChange_HandlesZeroPrevious()
    {
        var zero = MetricChange.Create(0m, 0m);
        var newer = MetricChange.Create(5m, 0m);
        Assert.Equal(0m, zero.PercentChange);
        Assert.True(newer.IsNew);
        Assert.Null(newer.PercentChange);
    }
}
