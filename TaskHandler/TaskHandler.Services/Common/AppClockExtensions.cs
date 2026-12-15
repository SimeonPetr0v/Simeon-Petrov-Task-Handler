using TaskHandler.Services.Common.Contracts;

namespace TaskHandler.Services.Common;

public static class AppClockExtensions
{
    public static DateTime ToLocal(this IAppClock clock, DateTime utc)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), clock.TimeZone);
    }

    public static DateTime ToUtc(this IAppClock clock, DateOnly date, TimeOnly time)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(local, clock.TimeZone);
    }

    public static DateOnly Today(this IAppClock clock)
    {
        return DateOnly.FromDateTime(clock.ToLocal(clock.UtcNow));
    }

    public static DateOnly StartOfWeek(DateOnly date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-daysSinceMonday);
    }
}
