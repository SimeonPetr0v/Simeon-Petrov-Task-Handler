using TaskHandler.Services.Common.Contracts;

namespace TaskHandler.Tests;

public class FakeClock(DateTime utcNow) : IAppClock
{
    public DateTime UtcNow { get; set; } = utcNow;

    public TimeZoneInfo TimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");
}
