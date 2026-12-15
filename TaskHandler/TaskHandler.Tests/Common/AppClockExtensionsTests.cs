using TaskHandler.Services.Common;

namespace TaskHandler.Tests.Common;

public class AppClockExtensionsTests
{
    private readonly FakeClock clock = new(new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc));

    [Theory]
    [InlineData("2026-12-14", "2026-12-14")]
    [InlineData("2026-12-16", "2026-12-14")]
    [InlineData("2026-12-20", "2026-12-14")]
    [InlineData("2026-12-21", "2026-12-21")]
    public void StartOfWeek_ReturnsMonday(string date, string expectedMonday)
    {
        Assert.Equal(DateOnly.Parse(expectedMonday), AppClockExtensions.StartOfWeek(DateOnly.Parse(date)));
    }

    [Fact]
    public void ToUtc_InWinter_SubtractsTwoHours()
    {
        var utc = clock.ToUtc(new DateOnly(2026, 12, 14), new TimeOnly(9, 0));

        Assert.Equal(new DateTime(2026, 12, 14, 7, 0, 0), utc);
    }

    [Fact]
    public void ToUtc_InSummer_SubtractsThreeHours()
    {
        var utc = clock.ToUtc(new DateOnly(2026, 7, 1), new TimeOnly(9, 0));

        Assert.Equal(new DateTime(2026, 7, 1, 6, 0, 0), utc);
    }

    [Fact]
    public void ToLocal_IsInverseOfToUtc()
    {
        var utc = clock.ToUtc(new DateOnly(2026, 12, 14), new TimeOnly(17, 45));

        Assert.Equal(new DateTime(2026, 12, 14, 17, 45, 0), clock.ToLocal(utc));
    }

    [Fact]
    public void Today_UsesLocalDate()
    {
        clock.UtcNow = new DateTime(2026, 12, 14, 22, 30, 0, DateTimeKind.Utc);

        Assert.Equal(new DateOnly(2026, 12, 15), clock.Today());
    }
}
