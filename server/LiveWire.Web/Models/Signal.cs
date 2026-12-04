namespace LiveWire.Web.Models;

public sealed class Signal
{
    public long Id { get; set; }
    public string Platform { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public string Timeframe { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public double Price { get; set; }
    public double Ema20 { get; set; }
    public double Ema50 { get; set; }
    public DateTime BarTimeUtc { get; set; }
    public DateTime SentAtUtc { get; set; }
    public DateTime ReceivedAtUtc { get; set; }

    /// <summary>Server-computed unique key. Never trusted from the client.</summary>
    public string DedupeKey { get; set; } = string.Empty;

    public string? DiscordMessageId { get; set; }
    public string DiscordStatus { get; set; } = Models.DiscordStatus.None;
}
