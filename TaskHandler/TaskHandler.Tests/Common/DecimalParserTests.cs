using TaskHandler.Services.Common;

namespace TaskHandler.Tests.Common;

public class DecimalParserTests
{
    [Theory]
    [InlineData("40,50", 40.50)]
    [InlineData("40.50", 40.50)]
    [InlineData("1 234,5", 1234.5)]
    [InlineData("1 234,5", 1234.5)]
    [InlineData("0", 0)]
    [InlineData("-3,25", -3.25)]
    public void TryParse_AcceptsCommaAndDot(string input, double expected)
    {
        var parsed = DecimalParser.TryParse(input, out var value);

        Assert.True(parsed);
        Assert.Equal((decimal)expected, value);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("40,50,10")]
    [InlineData("1e5")]
    public void TryParse_RejectsInvalidInput(string input)
    {
        Assert.False(DecimalParser.TryParse(input, out _));
    }
}
