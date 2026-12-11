using System.Globalization;

namespace TaskHandler.Services.Common;

public static class DecimalParser
{
    public static bool TryParse(string rawValue, out decimal value)
    {
        var normalized = rawValue
            .Replace(" ", string.Empty)
            .Replace(" ", string.Empty)
            .Replace(',', '.');

        return decimal.TryParse(
            normalized,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out value);
    }
}
