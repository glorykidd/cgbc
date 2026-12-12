using System.Globalization;

namespace cgbc.Web.Models;

public static class GriefShareMonths
{
    public static string Name(int month) =>
        month is >= 1 and <= 12 ? CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month) : "Unknown";
}
