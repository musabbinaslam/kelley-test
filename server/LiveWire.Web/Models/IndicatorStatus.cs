namespace LiveWire.Web.Models;

/// <summary>Latest EMA snapshot per platform + symbol + timeframe.</summary>
public sealed class IndicatorStatus
{
    public long Id { get; set; }
    public string Platform { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public string Timeframe { get; set; } = string.Empty;
    public double Ema20 { get; set; }
    public double Ema50 { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
