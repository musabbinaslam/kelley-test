namespace LiveWire.Web;

public sealed class LiveWireOptions
{
    public const string SectionName = "LiveWire";

    /// <summary>Shared secret compared to the X-Api-Key header (constant time).</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>SQLite connection string. Prefer an absolute path in tests.</summary>
    public string ConnectionString { get; set; } = "Data Source=Data/livewire.db";

    /// <summary>Reject barTimeUtc more than this many minutes in the future.</summary>
    public int MaxFutureSkewMinutes { get; set; } = 5;

    /// <summary>
    /// Store but do not notify Discord when barTimeUtc is older than this window.
    /// Protects against an indicator that wrongly replays history.
    /// </summary>
    public int StaleSignalMinutes { get; set; } = 10;
}
