using LiveWire.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace LiveWire.Web.Data;

public static class ConfigSeeder
{
    public static async Task EnsureDefaultsAsync(LiveWireDbContext db, CancellationToken cancellationToken = default)
    {
        await EnsureAsync(db, "dashboard", DefaultDashboardJson, cancellationToken);
        await EnsureAsync(db, "ninjatrader", DefaultNinjaTraderJson, cancellationToken);
        await EnsureAsync(db, "discord", DefaultDiscordJson, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureAsync(
        LiveWireDbContext db,
        string key,
        string json,
        CancellationToken cancellationToken)
    {
        bool exists = await db.ConfigEntries.AnyAsync(x => x.Key == key, cancellationToken);
        if (exists)
        {
            return;
        }

        db.ConfigEntries.Add(new ConfigEntry
        {
            Key = key,
            JsonValue = json,
            Version = 1,
            UpdatedAtUtc = DateTime.UtcNow
        });
    }

    private const string DefaultDashboardJson =
        """{"title":"LiveWire EMA","bullishColor":"#00C853","bearishColor":"#D50000","showEma":true,"showHistory":true}""";

    private const string DefaultNinjaTraderJson =
        """{"ema20Color":"#1E90FF","ema50Color":"#FF8C00","lineThickness":2,"bullishArrowColor":"#00C853","bearishArrowColor":"#D50000","showArrows":true,"version":1,"pollSeconds":30}""";

    private const string DefaultDiscordJson =
        """{"enabled":true,"title":"EMA Crossover","description":"","bullishColor":"#00C853","bearishColor":"#D50000","footerText":"LiveWire","fields":{"platform":true,"symbol":true,"timeframe":true,"price":true,"ema20":true,"ema50":true,"time":true}}""";
}
