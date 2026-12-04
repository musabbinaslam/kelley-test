using System.Text.Json;
using LiveWire.Core;
using LiveWire.Web.Data;
using LiveWire.Web.Discord;
using LiveWire.Web.Hubs;
using LiveWire.Web.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace LiveWire.Web.Services;

public sealed class ConfigService
{
    public static readonly HashSet<string> AllowedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "dashboard",
        "ninjatrader",
        "discord"
    };

    private readonly LiveWireDbContext _db;
    private readonly IHubContext<SignalsHub> _hub;

    public ConfigService(LiveWireDbContext db, IHubContext<SignalsHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    public async Task<ConfigEntry?> GetAsync(string name, CancellationToken cancellationToken)
    {
        if (!AllowedKeys.Contains(name))
        {
            return null;
        }

        return await _db.ConfigEntries.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Key == name.ToLowerInvariant(), cancellationToken);
    }

    public async Task<(ConfigEntry? Entry, IDictionary<string, string[]>? Errors)> SaveAsync(
        string name,
        string jsonValue,
        CancellationToken cancellationToken)
    {
        string key = name.Trim().ToLowerInvariant();
        if (!AllowedKeys.Contains(key))
        {
            return (null, new Dictionary<string, string[]>
            {
                ["name"] = new[] { "Must be dashboard, ninjatrader, or discord." }
            });
        }

        if (!TryValidate(key, jsonValue, out var normalisedJson, out var errors))
        {
            return (null, errors);
        }

        var entry = await _db.ConfigEntries.SingleOrDefaultAsync(x => x.Key == key, cancellationToken);
        if (entry is null)
        {
            entry = new ConfigEntry
            {
                Key = key,
                JsonValue = normalisedJson,
                Version = 1,
                UpdatedAtUtc = DateTime.UtcNow
            };
            _db.ConfigEntries.Add(entry);
        }
        else
        {
            entry.JsonValue = normalisedJson;
            entry.Version += 1;
            entry.UpdatedAtUtc = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (key == "dashboard")
        {
            object? config = JsonSerializer.Deserialize<JsonElement>(normalisedJson);
            await _hub.Clients.All.SendAsync(
                "dashboardConfigChanged",
                new { version = entry.Version, config },
                cancellationToken);
        }

        return (entry, null);
    }

    public async Task<object> GetNinjaTraderPublicAsync(CancellationToken cancellationToken)
    {
        var entry = await GetAsync("ninjatrader", cancellationToken);
        var map = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (entry is not null && FlatJson.TryParseObject(entry.JsonValue, out var parsed) && parsed is not null)
        {
            foreach (var pair in parsed)
            {
                map[pair.Key] = pair.Value ?? string.Empty;
            }
        }

        // Always expose version + pollSeconds for ConfigPoller.
        if (!map.ContainsKey("version"))
        {
            map["version"] = entry?.Version ?? 1;
        }

        if (!map.ContainsKey("pollSeconds"))
        {
            map["pollSeconds"] = 30d;
        }

        // Prefer DB version field as source of truth for apply-on-change.
        map["version"] = entry?.Version ?? 1;
        return map;
    }

    private static bool TryValidate(
        string key,
        string jsonValue,
        out string normalisedJson,
        out Dictionary<string, string[]> errors)
    {
        normalisedJson = jsonValue;
        errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(jsonValue))
        {
            errors["json"] = new[] { "JSON body is required." };
            return false;
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(jsonValue);
        }
        catch (JsonException)
        {
            errors["json"] = new[] { "Invalid JSON." };
            return false;
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors["json"] = new[] { "JSON must be an object." };
                return false;
            }

            if (key == "ninjatrader")
            {
                // Field-by-field validation via shared Core helper.
                if (!FlatJson.TryParseObject(jsonValue, out var map) || map is null)
                {
                    errors["json"] = new[] { "Unable to parse NinjaTrader config." };
                    return false;
                }

                var applied = NinjaTraderAppearanceConfig.ApplyValidated(
                    NinjaTraderAppearanceConfig.CreateDefaults(),
                    map);

                // Reject wholly invalid colour if client sent a bad one and defaults replaced it
                // — ApplyValidated already keeps previous; here previous is defaults, so rebuild
                // a canonical JSON from the applied result for storage.
                normalisedJson = JsonSerializer.Serialize(new
                {
                    ema20Color = applied.Ema20Color,
                    ema50Color = applied.Ema50Color,
                    lineThickness = applied.LineThickness,
                    bullishArrowColor = applied.BullishArrowColor,
                    bearishArrowColor = applied.BearishArrowColor,
                    showArrows = applied.ShowArrows,
                    version = applied.Version,
                    pollSeconds = applied.PollSeconds
                });
                return true;
            }

            if (key == "discord")
            {
                var cfg = DiscordEmbedBuilder.ParseOrDefault(jsonValue);
                normalisedJson = JsonSerializer.Serialize(cfg);
                return true;
            }

            // dashboard — keep known shape loosely.
            normalisedJson = jsonValue.Trim();
            return true;
        }
    }
}
