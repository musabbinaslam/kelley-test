namespace LiveWire.Web.Discord;

/// <summary>Stored under ConfigEntry key "discord". Colours are hex; Discord API wants integers.</summary>
public sealed class DiscordEmbedConfig
{
    public bool Enabled { get; set; } = true;
    public string Title { get; set; } = "EMA Crossover";
    public string Description { get; set; } = string.Empty;
    public string BullishColor { get; set; } = "#00C853";
    public string BearishColor { get; set; } = "#D50000";
    public string FooterText { get; set; } = "LiveWire";
    public DiscordFieldVisibility Fields { get; set; } = new();
}

public sealed class DiscordFieldVisibility
{
    public bool Platform { get; set; } = true;
    public bool Symbol { get; set; } = true;
    public bool Timeframe { get; set; } = true;
    public bool Price { get; set; } = true;
    public bool Ema20 { get; set; } = true;
    public bool Ema50 { get; set; } = true;
    public bool Time { get; set; } = true;
}
