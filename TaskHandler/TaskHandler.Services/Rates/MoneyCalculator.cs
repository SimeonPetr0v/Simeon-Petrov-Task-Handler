namespace TaskHandler.Services.Rates;

public static class MoneyCalculator
{
    public static decimal? Amount(int durationMinutes, decimal? hourlyRate)
    {
        if (hourlyRate is null)
        {
            return null;
        }

        return Math.Round(durationMinutes * hourlyRate.Value / 60m, 2, MidpointRounding.AwayFromZero);
    }
}
