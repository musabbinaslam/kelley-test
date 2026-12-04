namespace LiveWire.Web.Services;

/// <summary>JSON body for POST /api/v1/signals (camelCase via ASP.NET defaults).</summary>
public sealed class SignalIngestRequest
{
    public string? Platform { get; set; }
    public string? Symbol { get; set; }
    public string? Timeframe { get; set; }
    public string? Direction { get; set; }
    public double? Price { get; set; }
    public double? Ema20 { get; set; }
    public double? Ema50 { get; set; }
    public DateTime? BarTimeUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public string? IndicatorVersion { get; set; }
}
