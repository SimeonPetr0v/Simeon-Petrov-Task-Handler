namespace TaskHandler.Web.Infrastructure;

public static class DisplayFormat
{
    public static string Duration(int minutes)
    {
        return $"{minutes / 60}:{minutes % 60:D2}";
    }

    public static string Money(decimal? amount)
    {
        return amount is null ? "—" : $"{amount:N2} лв.";
    }
}
