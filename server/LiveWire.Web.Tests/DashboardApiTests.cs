using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LiveWire.Web.Data;
using Microsoft.Extensions.DependencyInjection;

namespace LiveWire.Web.Tests;

public class DashboardApiTests
{
    [Fact]
    public async Task GetDashboard_IsPublic()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/dashboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("config", out _));
        Assert.True(doc.RootElement.TryGetProperty("recent", out _));
    }

    [Fact]
    public async Task AdminConfigPut_RequiresAuth()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PutAsync(
            "/api/v1/admin/config/dashboard",
            new StringContent("""{"title":"X"}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminConfigPut_UpdatesAndIncrementsVersion()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/v1/admin/login", new
        {
            username = factory.AdminUsername,
            password = factory.AdminPassword
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var put = await client.PutAsync(
            "/api/v1/admin/config/dashboard",
            new StringContent(
                """{"title":"Live Title","bullishColor":"#11AA22","bearishColor":"#AA1122","showEma":true,"showHistory":true}""",
                Encoding.UTF8,
                "application/json"));
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
        var entry = db.ConfigEntries.Single(x => x.Key == "dashboard");
        Assert.Contains("Live Title", entry.JsonValue);
        Assert.True(entry.Version >= 2);
    }

    [Fact]
    public async Task NinjaConfig_RequiresApiKey()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/config/ninjatrader")).StatusCode);

        client.DefaultRequestHeaders.Add("X-Api-Key", factory.ApiKey);
        var ok = await client.GetAsync("/api/v1/config/ninjatrader");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
    }

    [Fact]
    public async Task RootPage_ReturnsHtml()
    {
        await using var factory = new LiveWireWebApplicationFactory();
        var client = factory.CreateClient();
        var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = await response.Content.ReadAsStringAsync();
        Assert.Contains("LiveWire", html);
        Assert.Contains("dashboard.js", html);
    }
}
