using LiveWire.Web.Discord;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LiveWire.Web.Tests;

/// <summary>
/// Each factory instance gets its own temp SQLite file so tests do not share state.
/// </summary>
public sealed class LiveWireWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(
        Path.GetTempPath(),
        "livewire-test-" + Guid.NewGuid().ToString("N") + ".db");

    public string ApiKey { get; } = "test-api-key";
    public string AdminUsername { get; } = "admin";
    public string AdminPassword { get; } = "test-admin-password";
    public FakeDiscordWebhookClient Discord { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        var hasher = new PasswordHasher<string>();
        string hash = hasher.HashPassword(AdminUsername, AdminPassword);

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LiveWire:ApiKey"] = ApiKey,
                ["LiveWire:ConnectionString"] = "Data Source=" + _dbPath,
                ["LiveWire:StaleSignalMinutes"] = "10",
                ["LiveWire:MaxFutureSkewMinutes"] = "5",
                ["Admin:Username"] = AdminUsername,
                ["Admin:PasswordHash"] = hash
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDiscordWebhookClient>();
            services.AddSingleton<IDiscordWebhookClient>(Discord);
        });
    }

    /// <summary>Store a dummy webhook URL so the background sender will call the fake client.</summary>
    public async Task EnsureWebhookConfiguredAsync()
    {
        using var scope = Services.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<DiscordWebhookStore>();
        await store.SetWebhookUrlAsync("https://discord.com/api/webhooks/1/test-token", CancellationToken.None);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        try
        {
            if (File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }
        }
        catch
        {
            // Best-effort cleanup.
        }
    }
}
