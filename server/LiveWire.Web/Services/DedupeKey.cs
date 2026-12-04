using System.Globalization;

namespace LiveWire.Web.Services;

public static class DedupeKey
{
    /// <summary>
    /// lower(platform) | symbol | timeframe | barTimeUtc (to the second) | direction
    /// </summary>
    public static string Compute(string platform, string symbol, string timeframe, DateTime barTimeUtc, string direction)
    {
        DateTime truncated = new DateTime(
            barTimeUtc.Year,
            barTimeUtc.Month,
            barTimeUtc.Day,
            barTimeUtc.Hour,
            barTimeUtc.Minute,
            barTimeUtc.Second,
            DateTimeKind.Utc);

        string bar = truncated.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return string.Join(
            "|",
            platform.ToLowerInvariant(),
            symbol,
            timeframe,
            bar,
            direction.ToLowerInvariant());
    }
}
