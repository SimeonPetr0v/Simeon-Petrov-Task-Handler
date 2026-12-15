namespace TaskHandler.Services.Common.Contracts;

public interface IAppClock
{
    DateTime UtcNow { get; }

    TimeZoneInfo TimeZone { get; }
}
