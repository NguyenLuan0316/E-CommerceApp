using EcommerceAnalytics.Infrastructure;

namespace EcommerceAnalytics.Infrastructure.Tests;

public sealed class ExcelValueParserTests
{
    [Fact] public void ParsesVnd() => Assert.Equal(35365952m, ExcelValueParser.Vnd("35.365.952"));
    [Fact] public void ParsesPercentageOnce() => Assert.Equal(0.0415m, ExcelValueParser.Percentage("4,15%"));
    [Theory]
    [InlineData("")]
    [InlineData("-")]
    public void ParsesNullInteger(string value) => Assert.Null(ExcelValueParser.Integer(value));
    [Fact] public void KeepsIdentifierAsText() => Assert.Equal("001234", ExcelValueParser.Identifier("001234"));
}
