using System.Globalization;
using System.Text.Json;
using LiveWire.Web.Models;

namespace LiveWire.Web.Discord;

public static class DiscordEmbedBuilder
{
    public static object BuildPayload(Signal signal, DiscordEmbedConfig config)
    {
        return new
        {
            embeds = new[] { BuildEmbed(signal, config) }
        };
    }

    public static object BuildTestPayload(DiscordEmbedConfig config)
    {
        var sample = new Signal
        {
            Platform = "NinjaTrader",
            Symbol = "ES TEST",
            Timeframe = "1m",
            Direction = "bullish",
            Price = 6000,
            Ema20 = 5998,
            Ema50 = 5995,
            BarTimeUtc = DateTime.UtcNow
        };

        return BuildPayload(sample, config);
    }

    public static object BuildEmbed(Signal signal, DiscordEmbedConfig config)
    {
        bool bullish = string.Equals(signal.Direction, "bullish", StringComparison.OrdinalIgnoreCase);
        string colorHex = bullish ? config.BullishColor : config.BearishColor;
        int color = HexToDiscordInt(colorHex);

        var fields = new List<object>();
        var visibility = config.Fields ?? new DiscordFieldVisibility();

        if (visibility.Platform)
        {
            fields.Add(Field("Platform", signal.Platform));
        }

        if (visibility.Symbol)
        {
            fields.Add(Field("Symbol", signal.Symbol));
        }

        if (visibility.Timeframe)
        {
            fields.Add(Field("Timeframe", signal.Timeframe));
        }

        if (visibility.Price)
        {
            fields.Add(Field("Price", signal.Price.ToString("G", CultureInfo.InvariantCulture)));
        }

        if (visibility.Ema20)
        {
            fields.Add(Field("EMA 20", signal.Ema20.ToString("G", CultureInfo.InvariantCulture)));
        }

        if (visibility.Ema50)
        {
            fields.Add(Field("EMA 50", signal.Ema50.ToString("G", CultureInfo.InvariantCulture)));
        }

        if (visibility.Time)
        {
            fields.Add(Field(
                "Bar time (UTC)",
                signal.BarTimeUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "Z"));
        }

        string title = string.IsNullOrWhiteSpace(config.Title) ? "EMA Crossover" : config.Title;
        title = title + " — " + (bullish ? "Bullish" : "Bearish");

        return new
        {
            title,
            description = string.IsNullOrWhiteSpace(config.Description) ? null : config.Description,
            color,
            fields,
            footer = string.IsNullOrWhiteSpace(config.FooterText)
                ? null
                : new { text = config.FooterText },
            timestamp = signal.BarTimeUtc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture)
        };
    }

    public static int HexToDiscordInt(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return 0;
        }

        string value = hex.Trim();
        if (value.StartsWith('#'))
        {
            value = value[1..];
        }

        if (value.Length != 6)
        {
            return 0;
        }

        return int.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int color)
            ? color
            : 0;
    }

    public static DiscordEmbedConfig ParseOrDefault(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new DiscordEmbedConfig();
        }

        try
        {
            var config = JsonSerializer.Deserialize<DiscordEmbedConfig>(
                json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return config ?? new DiscordEmbedConfig();
        }
        catch (JsonException)
        {
            return new DiscordEmbedConfig();
        }
    }

    private static object Field(string name, string value) =>
        new { name, value, inline = true };
}
