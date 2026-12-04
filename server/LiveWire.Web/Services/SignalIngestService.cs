using LiveWire.Core;
using LiveWire.Web.Data;
using LiveWire.Web.Discord;
using LiveWire.Web.Hubs;
using LiveWire.Web.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LiveWire.Web.Services;

public sealed class SignalIngestService
{
    private static readonly HashSet<string> AllowedPlatforms = new(StringComparer.Ordinal)
    {
        "NinjaTrader",
        "Quantower",
        "SierraChart"
    };

    private static readonly HashSet<string> AllowedDirections = new(StringComparer.Ordinal)
    {
        "bullish",
        "bearish"
    };

    private readonly LiveWireDbContext _db;
    private readonly LiveWireOptions _options;
    private readonly DiscordJobQueue _discordQueue;
    private readonly IHubContext<SignalsHub> _hub;
    private readonly ILogger<SignalIngestService> _logger;
    private readonly TimeProvider _time;

    public SignalIngestService(
        LiveWireDbContext db,
        IOptions<LiveWireOptions> options,
        DiscordJobQueue discordQueue,
        IHubContext<SignalsHub> hub,
        ILogger<SignalIngestService> logger,
        TimeProvider? time = null)
    {
        _db = db;
        _options = options.Value;
        _discordQueue = discordQueue;
        _hub = hub;
        _logger = logger;
        _time = time ?? TimeProvider.System;
    }

    public async Task<SignalIngestResult> IngestAsync(SignalIngestRequest request, CancellationToken cancellationToken)
    {
        if (!TryValidate(request, out var errors, out var normalised))
        {
            _logger.LogWarning(
                "Signal rejected: {Errors}",
                string.Join("; ", errors.SelectMany(kv => kv.Value.Select(v => kv.Key + ": " + v))));
            return SignalIngestResult.Invalid(errors);
        }

        string dedupeKey = DedupeKey.Compute(
            normalised.Platform,
            normalised.Symbol,
            normalised.Timeframe,
            normalised.BarTimeUtc,
            normalised.Direction);

        DateTime now = _time.GetUtcNow().UtcDateTime;
        bool stale = (now - normalised.BarTimeUtc) > TimeSpan.FromMinutes(_options.StaleSignalMinutes);

        var signal = new Signal
        {
            Platform = normalised.Platform,
            Symbol = normalised.Symbol,
            Timeframe = normalised.Timeframe,
            Direction = normalised.Direction,
            Price = normalised.Price,
            Ema20 = normalised.Ema20,
            Ema50 = normalised.Ema50,
            BarTimeUtc = normalised.BarTimeUtc,
            SentAtUtc = normalised.SentAtUtc,
            ReceivedAtUtc = now,
            DedupeKey = dedupeKey,
            DiscordStatus = stale ? DiscordStatus.SkippedStale : DiscordStatus.Pending
        };

        _db.Signals.Add(signal);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Unique index is the race-safe dedupe — do not check-then-insert.
            _db.Entry(signal).State = EntityState.Detached;
            _logger.LogInformation(
                "Signal duplicate: {Platform} {Symbol} {Timeframe} {Direction} {BarTimeUtc}",
                normalised.Platform,
                normalised.Symbol,
                normalised.Timeframe,
                normalised.Direction,
                normalised.BarTimeUtc);
            return SignalIngestResult.Duplicate();
        }

        await UpsertIndicatorStatusAsync(normalised, now, cancellationToken);

        await _hub.Clients.All.SendAsync(
            "signalReceived",
            DashboardService.MapSignal(signal),
            cancellationToken);

        await _hub.Clients.All.SendAsync(
            "statusUpdated",
            new
            {
                platform = normalised.Platform,
                symbol = normalised.Symbol,
                timeframe = normalised.Timeframe,
                ema20 = normalised.Ema20,
                ema50 = normalised.Ema50,
                updatedAtUtc = now
            },
            cancellationToken);

        // Never call Discord inside the request — enqueue and return.
        if (!stale)
        {
            _discordQueue.Enqueue(new DiscordJob(DiscordJobKind.SendSignal, signal.Id));
        }

        _logger.LogInformation(
            "Signal accepted: id={Id} {Platform} {Symbol} {Timeframe} {Direction} stale={Stale}",
            signal.Id,
            signal.Platform,
            signal.Symbol,
            signal.Timeframe,
            signal.Direction,
            stale);

        return SignalIngestResult.Created(signal);
    }

    private async Task UpsertIndicatorStatusAsync(
        NormalisedSignal normalised,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var status = await _db.IndicatorStatuses.SingleOrDefaultAsync(
            x => x.Platform == normalised.Platform
                 && x.Symbol == normalised.Symbol
                 && x.Timeframe == normalised.Timeframe,
            cancellationToken);

        if (status is null)
        {
            _db.IndicatorStatuses.Add(new IndicatorStatus
            {
                Platform = normalised.Platform,
                Symbol = normalised.Symbol,
                Timeframe = normalised.Timeframe,
                Ema20 = normalised.Ema20,
                Ema50 = normalised.Ema50,
                UpdatedAtUtc = now
            });
        }
        else
        {
            status.Ema20 = normalised.Ema20;
            status.Ema50 = normalised.Ema50;
            status.UpdatedAtUtc = now;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private bool TryValidate(
        SignalIngestRequest request,
        out Dictionary<string, string[]> errors,
        out NormalisedSignal normalised)
    {
        errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        normalised = default!;

        string? platform = request.Platform?.Trim();
        if (string.IsNullOrEmpty(platform) || !AllowedPlatforms.Contains(platform))
        {
            AddError(errors, "platform", "Must be exactly NinjaTrader, Quantower, or SierraChart.");
        }

        string? symbol = request.Symbol?.Trim();
        if (string.IsNullOrEmpty(symbol) || symbol.Length > 64)
        {
            AddError(errors, "symbol", "Must be 1 to 64 characters.");
        }

        string? timeframeRaw = request.Timeframe?.Trim();
        string? timeframe = null;
        if (string.IsNullOrEmpty(timeframeRaw) || !TimeframeFormat.TryNormalize(timeframeRaw, out timeframe))
        {
            AddError(errors, "timeframe", "Must be number + unit (s m h D W t v r), e.g. 1m or 500t.");
        }

        string? direction = request.Direction?.Trim();
        if (string.IsNullOrEmpty(direction) || !AllowedDirections.Contains(direction))
        {
            AddError(errors, "direction", "Must be bullish or bearish.");
        }

        if (!request.Price.HasValue || !IsFinitePositive(request.Price.Value))
        {
            AddError(errors, "price", "Must be a finite positive number.");
        }

        if (!request.Ema20.HasValue || !IsFinite(request.Ema20.Value))
        {
            AddError(errors, "ema20", "Must be a finite number.");
        }

        if (!request.Ema50.HasValue || !IsFinite(request.Ema50.Value))
        {
            AddError(errors, "ema50", "Must be a finite number.");
        }

        if (!request.BarTimeUtc.HasValue)
        {
            AddError(errors, "barTimeUtc", "Required.");
        }
        else
        {
            DateTime bar = AsUtc(request.BarTimeUtc.Value);
            DateTime now = _time.GetUtcNow().UtcDateTime;
            if (bar > now.AddMinutes(_options.MaxFutureSkewMinutes))
            {
                AddError(errors, "barTimeUtc", $"Must not be more than {_options.MaxFutureSkewMinutes} minutes in the future.");
            }
        }

        if (!request.SentAtUtc.HasValue)
        {
            AddError(errors, "sentAtUtc", "Required.");
        }

        if (string.IsNullOrWhiteSpace(request.IndicatorVersion))
        {
            AddError(errors, "indicatorVersion", "Required.");
        }

        if (errors.Count > 0)
        {
            return false;
        }

        normalised = new NormalisedSignal(
            platform!,
            symbol!,
            timeframe!,
            direction!,
            request.Price!.Value,
            request.Ema20!.Value,
            request.Ema50!.Value,
            AsUtc(request.BarTimeUtc!.Value),
            AsUtc(request.SentAtUtc!.Value),
            request.IndicatorVersion!.Trim());

        return true;
    }

    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

    private static bool IsFinitePositive(double value) => IsFinite(value) && value > 0;

    private static DateTime AsUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    private static void AddError(Dictionary<string, string[]> errors, string key, string message)
    {
        if (errors.TryGetValue(key, out var existing))
        {
            var list = existing.ToList();
            list.Add(message);
            errors[key] = list.ToArray();
        }
        else
        {
            errors[key] = new[] { message };
        }
    }

    private static bool IsUniqueViolation(DbUpdateException ex)
    {
        // SQLite unique constraint failures surface as SqliteException with code 19 (Constraint).
        for (Exception? current = ex; current != null; current = current.InnerException)
        {
            if (current is SqliteException sqlite)
            {
                return sqlite.SqliteErrorCode == 19
                    || sqlite.SqliteExtendedErrorCode == 2067; // SQLITE_CONSTRAINT_UNIQUE
            }

            string message = current.Message;
            if (message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase)
                || message.Contains("UNIQUE constraint", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private readonly record struct NormalisedSignal(
        string Platform,
        string Symbol,
        string Timeframe,
        string Direction,
        double Price,
        double Ema20,
        double Ema50,
        DateTime BarTimeUtc,
        DateTime SentAtUtc,
        string IndicatorVersion);
}
