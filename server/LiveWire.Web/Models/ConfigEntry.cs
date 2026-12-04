namespace LiveWire.Web.Models;

public sealed class ConfigEntry
{
    public long Id { get; set; }

    /// <summary>One of: dashboard, ninjatrader, discord.</summary>
    public string Key { get; set; } = string.Empty;

    public string JsonValue { get; set; } = "{}";
    public int Version { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
