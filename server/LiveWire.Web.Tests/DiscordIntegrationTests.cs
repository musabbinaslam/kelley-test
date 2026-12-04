using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Threading;
using LiveWire.Web.Data;
using LiveWire.Web.Discord;
using LiveWire.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LiveWire.Web.Tests;

public class DiscordIntegrationTests
{
    [Fact]
    public async Task NewSignal_EnqueuesOneDiscordPost_WithWaitTrue()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();
        await factory.EnsureWebhookConfiguredAsync();
        client.DefaultRequestHeaders.Add("X-Api-Key", factory.ApiKey);

        var response = await client.PostAsync("/api/v1/signals", JsonContent(SampleJson("DISC-ES-1")));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        Assert.True(SpinWait.SpinUntil(
            () => factory.Discord.Calls.Any(c => c.Method == "POST"),
            TimeSpan.FromSeconds(5)));

        var post = factory.Discord.Calls.First(c => c.Method == "POST");
        Assert.Contains("wait=true", post.Url, StringComparison.OrdinalIgnoreCase);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
        Assert.True(SpinWait.SpinUntil(
            () => db.Signals.AsNoTracking().Single(x => x.Symbol == "DISC-ES-1").DiscordStatus == DiscordStatus.Sent,
            TimeSpan.FromSeconds(5)));

        var signal = await db.Signals.AsNoTracking().SingleAsync(x => x.Symbol == "DISC-ES-1");
        Assert.Equal("discord-msg-1", signal.DiscordMessageId);
    }

    [Fact]
    public async Task DuplicateSignal_DoesNotEnqueueSecondDiscordJob()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();
        await factory.EnsureWebhookConfiguredAsync();
        client.DefaultRequestHeaders.Add("X-Api-Key", factory.ApiKey);

        string json = SampleJson("DUP-ES");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsync("/api/v1/signals", JsonContent(json))).StatusCode);
        Assert.True(SpinWait.SpinUntil(() => factory.Discord.Calls.Count >= 1, TimeSpan.FromSeconds(5)));

        int afterFirst = factory.Discord.Calls.Count;
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/v1/signals", JsonContent(json))).StatusCode);

        await Task.Delay(500);
        Assert.Equal(afterFirst, factory.Discord.Calls.Count);
    }

    [Fact]
    public async Task StaleSignal_DoesNotNotifyDiscord()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();
        await factory.EnsureWebhookConfiguredAsync();
        client.DefaultRequestHeaders.Add("X-Api-Key", factory.ApiKey);

        string stale = DateTime.UtcNow.AddMinutes(-30).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'");
        string sent = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");
        var response = await client.PostAsync(
            "/api/v1/signals",
            JsonContent(SampleJson("STALE-DISC", barTimeUtc: stale, sentAtUtc: sent)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await Task.Delay(500);
        Assert.Empty(factory.Discord.Calls);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
        var signal = await db.Signals.SingleAsync(x => x.Symbol == "STALE-DISC");
        Assert.Equal(DiscordStatus.SkippedStale, signal.DiscordStatus);
    }

    [Fact]
    public async Task Resync_PatchesExistingMessageId()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        factory.Discord.NextMessageId = "msg-42";
        var client = factory.CreateClient();
        await factory.EnsureWebhookConfiguredAsync();
        client.DefaultRequestHeaders.Add("X-Api-Key", factory.ApiKey);

        Assert.Equal(
            HttpStatusCode.Created,
            (await client.PostAsync("/api/v1/signals", JsonContent(SampleJson("RESYNC-ES")))).StatusCode);

        Assert.True(SpinWait.SpinUntil(
            () => factory.Discord.Calls.Any(c => c.Method == "POST"),
            TimeSpan.FromSeconds(5)));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
            Assert.True(SpinWait.SpinUntil(
                () => db.Signals.AsNoTracking().Single(x => x.Symbol == "RESYNC-ES").DiscordMessageId == "msg-42",
                TimeSpan.FromSeconds(5)));
        }

        await LoginAsync(client, factory);

        long signalId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
            signalId = (await db.Signals.SingleAsync(x => x.Symbol == "RESYNC-ES")).Id;
        }

        var resync = await client.PostAsync($"/api/v1/admin/discord/signals/{signalId}/resync", null);
        Assert.Equal(HttpStatusCode.Accepted, resync.StatusCode);

        Assert.True(SpinWait.SpinUntil(
            () => factory.Discord.Calls.Any(c => c.Method == "PATCH" && c.Url.Contains("/messages/msg-42", StringComparison.Ordinal)),
            TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task DiscordAdmin_RequiresAuth()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PutAsJsonAsync(
            "/api/v1/admin/discord/webhook",
            new { webhookUrl = "https://discord.com/api/webhooks/1/abc" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SetWebhook_ThenGet_ShowsConfiguredOnly()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();
        await LoginAsync(client, factory);

        var put = await client.PutAsJsonAsync(
            "/api/v1/admin/discord/webhook",
            new { webhookUrl = "https://discord.com/api/webhooks/1/token" });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var get = await client.GetAsync("/api/v1/admin/discord/webhook");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        string body = await get.Content.ReadAsStringAsync();
        Assert.Contains("\"configured\":true", body.Replace(" ", string.Empty));
        Assert.DoesNotContain("discord.com/api/webhooks", body);
    }

    private static async Task LoginAsync(HttpClient client, LiveWireWebApplicationFactory factory)
    {
        var login = await client.PostAsJsonAsync("/api/v1/admin/login", new
        {
            username = factory.AdminUsername,
            password = factory.AdminPassword
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    private static StringContent JsonContent(string json) =>
        new(json, Encoding.UTF8, "application/json");

    private static string SampleJson(
        string symbol,
        string? barTimeUtc = null,
        string? sentAtUtc = null)
    {
        DateTime bar = DateTime.UtcNow.AddMinutes(-2);
        bar = new DateTime(bar.Year, bar.Month, bar.Day, bar.Hour, bar.Minute, 0, DateTimeKind.Utc);
        barTimeUtc ??= bar.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'");
        sentAtUtc ??= DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");

        return $$"""
            {
              "platform": "NinjaTrader",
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
