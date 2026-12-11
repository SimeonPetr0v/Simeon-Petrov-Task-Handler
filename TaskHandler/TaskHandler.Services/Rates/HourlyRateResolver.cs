namespace TaskHandler.Services.Rates;

public static class HourlyRateResolver
{
    public static decimal? Resolve(decimal? memberRate, decimal? projectRate, decimal? userDefaultRate)
    {
        return memberRate ?? projectRate ?? userDefaultRate;
    }

    public static HourlyRateSource GetSource(decimal? memberRate, decimal? projectRate, decimal? userDefaultRate)
    {
        if (memberRate is not null)
        {
            return HourlyRateSource.Member;
        }

        if (projectRate is not null)
        {
            return HourlyRateSource.Project;
        }

        return userDefaultRate is not null ? HourlyRateSource.UserDefault : HourlyRateSource.None;
    }
}
