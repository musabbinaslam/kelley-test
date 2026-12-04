using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LiveWire:ApiKey"] = ApiKey,
                ["LiveWire:ConnectionString"] = "Data Source=" + _dbPath,
                ["LiveWire:StaleSignalMinutes"] = "10",
                ["LiveWire:MaxFutureSkewMinutes"] = "5"
            });
        });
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
