namespace EcommerceAnalytics.Domain;

public sealed record ProductMetric(
    Guid ProductId,
    string ProductCode,
    string ProductName,
    decimal? RevenueOrdered,
    long? ProductViews,
    long? ProductClicks,
    long? OrdersPlaced,
    bool HasData = true);

public sealed record KpiResult(
    decimal RevenueOrdered,
    long ProductViews,
    long ProductClicks,
    decimal? Ctr,
    long OrdersPlaced,
    decimal? OrderConversion,
    int SelectedProductCount,
    int ProductWithDataCount,
    int MissingProductCount);

public static class KpiCalculator
{
    public static KpiResult Aggregate(IEnumerable<ProductMetric> selectedProducts)
    {
        var all = selectedProducts.ToList();
        var withData = all.Where(x => x.HasData).ToList();
        var revenue = withData.Sum(x => x.RevenueOrdered ?? 0m);
        var views = withData.Sum(x => x.ProductViews ?? 0L);
        var clicks = withData.Sum(x => x.ProductClicks ?? 0L);
        var orders = withData.Sum(x => x.OrdersPlaced ?? 0L);

        return new KpiResult(
            revenue,
            views,
            clicks,
            views == 0 ? null : (decimal)clicks / views,
            orders,
            clicks == 0 ? null : (decimal)orders / clicks,
            all.Count,
            withData.Count,
            all.Count - withData.Count);
    }
}

public sealed record MetricChange(decimal? Current, decimal? Previous, decimal? Difference, decimal? PercentChange, bool IsNew)
{
    public static MetricChange Create(decimal? current, decimal? previous)
    {
        if (current is null || previous is null) return new(current, previous, null, null, false);
        var difference = current.Value - previous.Value;
        if (previous.Value == 0m)
            return new(current, previous, difference, current.Value > 0m ? null : 0m, current.Value > 0m);
        return new(current, previous, difference, difference / previous.Value, false);
    }
}

public static class ComparisonDateResolver
{
    public static (DateOnly Date, ComparisonRule? Rule) Resolve(DateOnly current, IEnumerable<ComparisonRule> rules)
    {
        var selected = rules.Where(x => x.IsEnabled && Matches(x, current))
            .OrderByDescending(x => x.Priority)
            .ThenByDescending(x => Specificity(x.RuleType))
            .FirstOrDefault();

        return selected is null
            ? (current.AddDays(-1), null)
            : (Apply(current, selected.ComparisonMode), selected);
    }

    private static bool Matches(ComparisonRule rule, DateOnly date) => rule.RuleType switch
    {
        ComparisonRuleType.ExactDate => rule.ExactMonth == date.Month && rule.ExactDay == date.Day,
        ComparisonRuleType.DoubleDate => date.Day == date.Month,
        ComparisonRuleType.DayOfMonth => rule.DayOfMonth == date.Day,
        ComparisonRuleType.DefaultPreviousDay => true,
        _ => false
    };

    private static int Specificity(ComparisonRuleType type) => type switch
    {
        ComparisonRuleType.ExactDate => 4,
        ComparisonRuleType.DoubleDate => 3,
        ComparisonRuleType.DayOfMonth => 2,
        _ => 1
    };

    private static DateOnly Apply(DateOnly date, ComparisonMode mode)
    {
        if (mode == ComparisonMode.PreviousDay) return date.AddDays(-1);
        var previousMonth = date.AddMonths(-1);
        return new DateOnly(previousMonth.Year, previousMonth.Month, Math.Min(date.Day, DateTime.DaysInMonth(previousMonth.Year, previousMonth.Month)));
    }

    public static IReadOnlyList<ComparisonRule> Defaults() =>
    [
        new() { Name = "Ngày kép", RuleType = ComparisonRuleType.DoubleDate, ComparisonMode = ComparisonMode.SameDayPreviousMonth, Priority = 300 },
        new() { Name = "Sale ngày 15", RuleType = ComparisonRuleType.DayOfMonth, DayOfMonth = 15, ComparisonMode = ComparisonMode.SameDayPreviousMonth, Priority = 200 },
        new() { Name = "Sale ngày 25", RuleType = ComparisonRuleType.DayOfMonth, DayOfMonth = 25, ComparisonMode = ComparisonMode.SameDayPreviousMonth, Priority = 200 },
        new() { Name = "Ngày liền trước", RuleType = ComparisonRuleType.DefaultPreviousDay, ComparisonMode = ComparisonMode.PreviousDay, Priority = 0 }
    ];
}
