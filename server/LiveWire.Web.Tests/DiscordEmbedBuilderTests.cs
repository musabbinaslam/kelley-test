using System.Text.Json;
using LiveWire.Web.Discord;
using LiveWire.Web.Models;

namespace LiveWire.Web.Tests;

public class DiscordEmbedBuilderTests
{
    [Fact]
    public void HexToDiscordInt_ParsesHashPrefixed()
    {
        Assert.Equal(0x00C853, DiscordEmbedBuilder.HexToDiscordInt("#00C853"));
        Assert.Equal(0xD50000, DiscordEmbedBuilder.HexToDiscordInt("D50000"));
    }

    [Fact]
    public void BuildPayload_IncludesBullishColorAndVisibleFields()
    {
        var signal = new Signal
        {
            Platform = "NinjaTrader",
            Symbol = "ES",
            Timeframe = "1m",
            Direction = "bullish",
            Price = 10,
            Ema20 = 9,
            Ema50 = 8,
            BarTimeUtc = new DateTime(2026, 12, 5, 14, 31, 0, DateTimeKind.Utc)
        };

        var config = new DiscordEmbedConfig
        {
            Title = "Cross",
            BullishColor = "#00C853",
            Fields = new DiscordFieldVisibility
            {
                Platform = true,
                Symbol = false,
                Timeframe = false,
                Price = true,
                Ema20 = false,
                Ema50 = false,
                Time = false
            }
        };

        string json = JsonSerializer.Serialize(DiscordEmbedBuilder.BuildPayload(signal, config));
        Assert.Contains("\"color\":" + 0x00C853, json);
        Assert.Contains("Bullish", json);
        Assert.Contains("Platform", json);
        Assert.Contains("Price", json);
        Assert.DoesNotContain("EMA 20", json);
    }
}
