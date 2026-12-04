using System.Net;
using System.Text;
using LiveWire.Web.Data;
using LiveWire.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LiveWire.Web.Tests;

public class SignalIngestTests : IClassFixture<LiveWireWebApplicationFactory>
{
    private readonly LiveWireWebApplicationFactory _factory;

    public SignalIngestTests(LiveWireWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Post_ValidSignal_Returns201_AndStoresRow()
    {
        var client = CreateClient();
        const string symbol = "VALID-ES";
        var response = await client.PostAsync("/api/v1/signals", JsonContent(SampleJson(symbol: symbol)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
        Assert.True(await db.Signals.AnyAsync(x => x.Symbol == symbol));
        Assert.True(await db.IndicatorStatuses.AnyAsync(x => x.Symbol == symbol));
    }

    [Fact]
    public async Task Post_SamePayloadTwice_Returns201Then200_OneRow()
    {
        // Fresh factory so row counts are isolated from other tests sharing the fixture.
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", factory.ApiKey);

        string json = SampleJson();
        var first = await client.PostAsync("/api/v1/signals", JsonContent(json));
        var second = await client.PostAsync("/api/v1/signals", JsonContent(json));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        string body = await second.Content.ReadAsStringAsync();
        Assert.Contains("\"duplicate\":true", body.Replace(" ", string.Empty));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
        Assert.Equal(1, await db.Signals.CountAsync());
    }

    [Fact]
    public async Task Post_MissingApiKey_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsync("/api/v1/signals", JsonContent(SampleJson()));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_WrongApiKey_Returns401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "wrong");
        var response = await client.PostAsync("/api/v1/signals", JsonContent(SampleJson()));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_InvalidPlatform_Returns400()
    {
        var client = CreateClient();
        string json = SampleJson(platform: "TradingView");
        var response = await client.PostAsync("/api/v1/signals", JsonContent(json));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_FutureBar_Returns400()
    {
        var client = CreateClient();
        string future = DateTime.UtcNow.AddMinutes(30).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'");
        string json = SampleJson(barTimeUtc: future, sentAtUtc: future);
        var response = await client.PostAsync("/api/v1/signals", JsonContent(json));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_StaleBar_StoresWithSkippedStale()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", factory.ApiKey);

        string stale = DateTime.UtcNow.AddMinutes(-30).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'");
        string sent = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");
        var response = await client.PostAsync(
            "/api/v1/signals",
            JsonContent(SampleJson(barTimeUtc: stale, sentAtUtc: sent, symbol: "STALE-ES")));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
        var signal = await db.Signals.SingleAsync(x => x.Symbol == "STALE-ES");
        Assert.Equal(DiscordStatus.SkippedStale, signal.DiscordStatus);
    }

    [Fact]
    public async Task Post_NonJsonContentType_StillAcceptsBody()
    {
        var client = CreateClient();
        var content = new StringContent(SampleJson(symbol: "FORM-ES"), Encoding.UTF8, "application/x-www-form-urlencoded");
        var response = await client.PostAsync("/api/v1/signals", content);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private HttpClient CreateClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", _factory.ApiKey);
        return client;
    }

    private static StringContent JsonContent(string json) =>
        new(json, Encoding.UTF8, "application/json");

    private static string SampleJson(
        string platform = "NinjaTrader",
        string symbol = "ES 03-27",
        string? barTimeUtc = null,
        string? sentAtUtc = null)
    {
        // Default to a recent closed bar so MaxFutureSkewMinutes does not reject the sample.
        DateTime bar = DateTime.UtcNow.AddMinutes(-2);
        bar = new DateTime(bar.Year, bar.Month, bar.Day, bar.Hour, bar.Minute, 0, DateTimeKind.Utc);
        barTimeUtc ??= bar.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'");
        sentAtUtc ??= DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");

        return $$"""
            {
              "platform": "{{platform}}",
              "symbol": "{{symbol}}",
              "timeframe": "1m",
              "direction": "bullish",
              "price": 6012.25,
              "ema20": 6010.84,
              "ema50": 6010.31,
              "barTimeUtc": "{{barTimeUtc}}",
              "sentAtUtc": "{{sentAtUtc}}",
              "indicatorVersion": "1.0.0"
            }
            """;
    }
}

