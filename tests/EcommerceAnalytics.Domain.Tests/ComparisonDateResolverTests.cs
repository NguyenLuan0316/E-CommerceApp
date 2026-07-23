using EcommerceAnalytics.Domain;

namespace EcommerceAnalytics.Domain.Tests;

public sealed class ComparisonDateResolverTests
{
    public static TheoryData<DateOnly, DateOnly> Cases => new()
    {
        { new(2026, 7, 22), new(2026, 7, 21) },
        { new(2026, 7, 15), new(2026, 6, 15) },
        { new(2026, 7, 7), new(2026, 6, 7) },
        { new(2026, 7, 25), new(2026, 6, 25) }
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Resolve_UsesSaleRules(DateOnly current, DateOnly expected)
    {
        var actual = ComparisonDateResolver.Resolve(current, ComparisonDateResolver.Defaults());
        Assert.Equal(expected, actual.Date);
    }

    [Fact]
    public void Resolve_UsesHigherPriorityRule()
    {
        var rules = ComparisonDateResolver.Defaults().Concat([
            new ComparisonRule { Name = "Override", RuleType = ComparisonRuleType.ExactDate, ExactMonth = 7, ExactDay = 22, ComparisonMode = ComparisonMode.SameDayPreviousMonth, Priority = 1000 }
        ]);
        Assert.Equal(new DateOnly(2026, 6, 22), ComparisonDateResolver.Resolve(new(2026, 7, 22), rules).Date);
    }
}
