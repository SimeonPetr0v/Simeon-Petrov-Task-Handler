using TaskHandler.Services.Rates;

namespace TaskHandler.Tests.Rates;

public class MoneyCalculatorTests
{
    [Theory]
    [InlineData(60, 40, 40)]
    [InlineData(90, 40, 60)]
    [InlineData(150, 40.50, 101.25)]
    [InlineData(10, 33.33, 5.56)]
    [InlineData(1, 0.30, 0.01)]
    public void Amount_IsMinutesTimesRateRoundedToStotinki(int minutes, double rate, double expected)
    {
        Assert.Equal((decimal)expected, MoneyCalculator.Amount(minutes, (decimal)rate));
    }

    [Fact]
    public void Amount_WithoutRate_IsNull()
    {
        Assert.Null(MoneyCalculator.Amount(60, null));
    }
}
