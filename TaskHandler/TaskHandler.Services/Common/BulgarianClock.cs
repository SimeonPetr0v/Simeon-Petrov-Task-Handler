using TaskHandler.Services.Common.Contracts;

namespace TaskHandler.Services.Common;

public class BulgarianClock : IAppClock
{
    private static readonly TimeZoneInfo Sofia = FindSofiaTimeZone();

    public DateTime UtcNow => DateTime.UtcNow;

    public TimeZoneInfo TimeZone => Sofia;

    private static TimeZoneInfo FindSofiaTimeZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Sofia", out var timeZone)
            || TimeZoneInfo.TryFindSystemTimeZoneById("FLE Standard Time", out timeZone))
        {
            return timeZone;
        }

        return TimeZoneInfo.Utc;
    }
}
