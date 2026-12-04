using System.Text.Json;
using LiveWire.Web.Data;
using LiveWire.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace LiveWire.Web.Services;

public sealed class DashboardService
{
    private readonly LiveWireDbContext _db;

    public DashboardService(LiveWireDbContext db)
    {
        _db = db;
    }

    public async Task<object> GetDashboardAsync(int historyLimit = 50, CancellationToken cancellationToken = default)
    {
        historyLimit = Math.Clamp(historyLimit, 1, 200);

        var configEntry = await _db.ConfigEntries.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Key == "dashboard", cancellationToken);

        object dashboardConfig = ParseJsonObject(configEntry?.JsonValue)
            ?? new
            {
                title = "LiveWire EMA",
                bullishColor = "#00C853",
                bearishColor = "#D50000",
                showEma = true,
                showHistory = true
            };

        var statuses = await _db.IndicatorStatuses.AsNoTracking()
            .OrderBy(x => x.Platform).ThenBy(x => x.Symbol).ThenBy(x => x.Timeframe)
            .ToListAsync(cancellationToken);

        // Latest confirmed crossover per platform (by bar time).
        // Load recent rows then pick max per platform — SQLite EF GroupBy+First is unreliable.
        var recentForLatest = await _db.Signals.AsNoTracking()
            .OrderByDescending(x => x.BarTimeUtc)
            .Take(500)
            .ToListAsync(cancellationToken);
        var latestPerPlatform = recentForLatest
            .GroupBy(x => x.Platform, StringComparer.Ordinal)
            .Select(g => g.First())
            .ToList();

        var history = await _db.Signals.AsNoTracking()
            .OrderByDescending(x => x.ReceivedAtUtc)
            .Take(historyLimit)
            .ToListAsync(cancellationToken);

        return new
        {
            config = dashboardConfig,
            configVersion = configEntry?.Version ?? 1,
            statuses = statuses.Select(MapStatus),
            latestByPlatform = latestPerPlatform.Select(MapSignal),
            recent = history.Select(MapSignal)
        };
    }

    public static object MapSignal(Signal s) => new
    {
        id = s.Id,
        platform = s.Platform,
        symbol = s.Symbol,
        timeframe = s.Timeframe,
        direction = s.Direction,
        price = s.Price,
        ema20 = s.Ema20,
        ema50 = s.Ema50,
        barTimeUtc = s.BarTimeUtc,
        sentAtUtc = s.SentAtUtc,
        receivedAtUtc = s.ReceivedAtUtc,
        discordStatus = s.DiscordStatus,
        discordMessageId = s.DiscordMessageId
    };

    public static object MapStatus(IndicatorStatus s) => new
    {
        platform = s.Platform,
        symbol = s.Symbol,
        timeframe = s.Timeframe,
        ema20 = s.Ema20,
        ema50 = s.Ema50,
        updatedAtUtc = s.UpdatedAtUtc
    };

    private static object? ParseJsonObject(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<JsonElement>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
