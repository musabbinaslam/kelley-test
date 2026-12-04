using System;
using System.Globalization;
using System.Threading;
using LiveWire.Core;

namespace LiveWire.Core.Tests;

public class FlatJsonTests
{
    [Fact]
    public void SerializeSignal_WritesCamelCaseAndInvariantNumbers()
    {
        var payload = new SignalPayload
        {
            Platform = "NinjaTrader",
            Symbol = "ES 03-27",
            Timeframe = "1m",
            Direction = "bullish",
            Price = 6012.25,
            Ema20 = 6010.84,
            Ema50 = 6010.31,
            BarTimeUtc = new DateTime(2026, 12, 5, 14, 31, 0, DateTimeKind.Utc),
            SentAtUtc = new DateTime(2026, 12, 5, 14, 31, 0, 412, DateTimeKind.Utc),
            IndicatorVersion = "1.0.0"
        };

        string json = FlatJson.SerializeSignal(payload);

        Assert.Contains("\"platform\":\"NinjaTrader\"", json);
        Assert.Contains("\"symbol\":\"ES 03-27\"", json);
        Assert.Contains("\"timeframe\":\"1m\"", json);
        Assert.Contains("\"direction\":\"bullish\"", json);
        Assert.Contains("\"price\":6012.25", json);
        Assert.Contains("\"ema20\":6010.84", json);
        Assert.Contains("\"ema50\":6010.31", json);
        Assert.Contains("\"barTimeUtc\":\"2026-12-05T14:31:00Z\"", json);
        Assert.Contains("\"sentAtUtc\":\"2026-12-05T14:31:00.412Z\"", json);
        Assert.Contains("\"indicatorVersion\":\"1.0.0\"", json);
        // Invariant culture: decimal point, never a locale comma inside numbers.
        Assert.DoesNotContain("6012,25", json);
    }

    [Fact]
    public void EscapeString_EscapesQuotesAndControls()
    {
        string escaped = FlatJson.EscapeString("a\"b\\c\n");
        Assert.Equal("a\\\"b\\\\c\\n", escaped);
    }

    [Fact]
    public void FormatNumber_IgnoresCurrentCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
            string formatted = FlatJson.FormatNumber(1234.5);
            Assert.Equal("1234.5", formatted);
            Assert.DoesNotContain(",", formatted);
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }

    [Fact]
    public void TryParseObject_ReadsFlatValues()
    {
        const string json = "{\"ema20Color\":\"#00FF00\",\"lineThickness\":3,\"showArrows\":true,\"version\":2}";
        Assert.True(FlatJson.TryParseObject(json, out var map));
        Assert.Equal("#00FF00", map["ema20Color"]);
        Assert.Equal(3d, map["lineThickness"]);
        Assert.Equal(true, map["showArrows"]);
        Assert.Equal(2d, map["version"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("{\"a\":")]
    [InlineData("{\"a\":{}}")]
    [InlineData("{\"a\":[1]}")]
    [InlineData("{\"a\":1")]
    [InlineData("not-json")]
    public void TryParseObject_Malformed_ReturnsFalse(string json)
    {
        Assert.False(FlatJson.TryParseObject(json, out _));
    }

    [Fact]
    public void Serialize_RoundTripsEscapedSymbol()
    {
        var payload = new SignalPayload
        {
            Platform = "Quantower",
            Symbol = "ABC\"DEF",
            Timeframe = "5m",
            Direction = "bearish",
            Price = 1,
            Ema20 = 1,
            Ema50 = 1,
            BarTimeUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            SentAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            IndicatorVersion = "1.0.0"
        };

        string json = FlatJson.SerializeSignal(payload);
        Assert.Contains("\"symbol\":\"ABC\\\"DEF\"", json);
        Assert.True(FlatJson.TryParseObject(json, out var map));
        Assert.Equal("ABC\"DEF", map["symbol"]);
    }
}
