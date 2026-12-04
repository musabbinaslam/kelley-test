using System.Text.Json;
using LiveWire.Web.Data;
using LiveWire.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace LiveWire.Web.Discord;

/// <summary>
/// Drains Discord jobs off the request thread: send embeds with ?wait=true,
/// store message ids, edit via PATCH on resync, honour 429 Retry-After.
/// </summary>
public sealed class DiscordSenderService : BackgroundService
{
    private static readonly TimeSpan[] Backoff =
    {
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(15)
    };

    private readonly DiscordJobQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DiscordSenderService> _logger;

    public DiscordSenderService(
        DiscordJobQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<DiscordSenderService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (DiscordJob job in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessAsync(job, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Discord job {Kind} signal={SignalId} failed unexpectedly", job.Kind, job.SignalId);
            }
        }
    }

    private async Task ProcessAsync(DiscordJob job, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
        var store = scope.ServiceProvider.GetRequiredService<DiscordWebhookStore>();
        var client = scope.ServiceProvider.GetRequiredService<IDiscordWebhookClient>();

        string? webhookUrl = await store.GetWebhookUrlAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            _logger.LogWarning("Discord job skipped: webhook not configured ({Kind})", job.Kind);
            if (job.Kind == DiscordJobKind.SendSignal && job.SignalId is long sid)
            {
                await MarkFailedAsync(db, sid, cancellationToken);
            }

            return;
        }

        DiscordEmbedConfig config = await LoadEmbedConfigAsync(db, cancellationToken);

        if (job.Kind == DiscordJobKind.SendSignal)
        {
            if (!config.Enabled)
            {
                _logger.LogInformation("Discord notifications disabled; leaving signal {Id} Pending untouched", job.SignalId);
                return;
            }

            await SendSignalAsync(db, client, webhookUrl, config, job.SignalId!.Value, cancellationToken);
            return;
        }

        if (job.Kind == DiscordJobKind.ResyncSignal)
        {
            await ResyncSignalAsync(db, client, webhookUrl, config, job.SignalId!.Value, cancellationToken);
            return;
        }

        if (job.Kind == DiscordJobKind.TestEmbed)
        {
            await SendWithRetriesAsync(
                client,
                DiscordWebhookStore.WithWaitTrue(webhookUrl),
                DiscordEmbedBuilder.BuildTestPayload(config),
                isPatch: false,
                cancellationToken);
        }
    }

    private async Task SendSignalAsync(
        LiveWireDbContext db,
        IDiscordWebhookClient client,
        string webhookUrl,
        DiscordEmbedConfig config,
        long signalId,
        CancellationToken cancellationToken)
    {
        var signal = await db.Signals.SingleOrDefaultAsync(x => x.Id == signalId, cancellationToken);
        if (signal is null)
        {
            return;
        }

        if (signal.DiscordStatus == DiscordStatus.SkippedStale)
        {
            return;
        }

        DiscordHttpResult result = await SendWithRetriesAsync(
            client,
            DiscordWebhookStore.WithWaitTrue(webhookUrl),
            DiscordEmbedBuilder.BuildPayload(signal, config),
            isPatch: false,
            cancellationToken);

        if (!result.Success)
        {
            signal.DiscordStatus = DiscordStatus.Failed;
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogWarning("Discord send failed for signal {Id}: HTTP {Status}", signalId, result.StatusCode);
            return;
        }

        string? messageId = TryReadMessageId(result.Body);
        signal.DiscordMessageId = messageId;
        signal.DiscordStatus = DiscordStatus.Sent;
        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Discord send OK for signal {Id} messageId={MessageId}", signalId, messageId);
    }

    private async Task ResyncSignalAsync(
        LiveWireDbContext db,
        IDiscordWebhookClient client,
        string webhookUrl,
        DiscordEmbedConfig config,
        long signalId,
        CancellationToken cancellationToken)
    {
        var signal = await db.Signals.SingleOrDefaultAsync(x => x.Id == signalId, cancellationToken);
        if (signal is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(signal.DiscordMessageId))
        {
            // No prior message — send fresh instead of inventing a delete/repost cycle.
            await SendSignalAsync(db, client, webhookUrl, config, signalId, cancellationToken);
            return;
        }

        string editUrl = DiscordWebhookStore.MessageEditUrl(webhookUrl, signal.DiscordMessageId);
        DiscordHttpResult result = await SendWithRetriesAsync(
            client,
            editUrl,
            DiscordEmbedBuilder.BuildPayload(signal, config),
            isPatch: true,
            cancellationToken);

        if (!result.Success)
        {
            _logger.LogWarning("Discord resync PATCH failed for signal {Id}: HTTP {Status}", signalId, result.StatusCode);
            return;
        }

        _logger.LogInformation("Discord resync OK for signal {Id} messageId={MessageId}", signalId, signal.DiscordMessageId);
    }

    private async Task<DiscordHttpResult> SendWithRetriesAsync(
        IDiscordWebhookClient client,
        string url,
        object payload,
        bool isPatch,
        CancellationToken cancellationToken)
    {
        DiscordHttpResult? last = null;
        for (int attempt = 0; attempt <= Backoff.Length; attempt++)
        {
            last = isPatch
                ? await client.PatchAsync(url, payload, cancellationToken)
                : await client.PostAsync(url, payload, cancellationToken);

            if (last.Success)
            {
                return last;
            }

            if (last.StatusCode == 429 && last.RetryAfter is TimeSpan wait)
            {
                _logger.LogWarning("Discord 429; waiting {Delay}", wait);
                await Task.Delay(wait, cancellationToken);
                continue;
            }

            if (attempt >= Backoff.Length)
            {
                break;
            }

            TimeSpan delay = Backoff[attempt];
            _logger.LogWarning(
                "Discord HTTP {Status} on attempt {Attempt}; retry in {Delay}",
                last.StatusCode,
                attempt + 1,
                delay);
            await Task.Delay(delay, cancellationToken);
        }

        return last ?? new DiscordHttpResult { StatusCode = 0 };
    }

    private static async Task<DiscordEmbedConfig> LoadEmbedConfigAsync(LiveWireDbContext db, CancellationToken cancellationToken)
    {
        var entry = await db.ConfigEntries.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Key == "discord", cancellationToken);
        return DiscordEmbedBuilder.ParseOrDefault(entry?.JsonValue);
    }

    private static async Task MarkFailedAsync(LiveWireDbContext db, long signalId, CancellationToken cancellationToken)
    {
        var signal = await db.Signals.SingleOrDefaultAsync(x => x.Id == signalId, cancellationToken);
        if (signal is null)
        {
            return;
        }

        signal.DiscordStatus = DiscordStatus.Failed;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string? TryReadMessageId(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("id", out var idProp))
            {
                return idProp.GetString();
            }
        }
        catch (JsonException)
        {
            // ignore
        }

        return null;
    }
}
