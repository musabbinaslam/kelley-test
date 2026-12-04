using LiveWire.Web.Data;
using LiveWire.Web.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace LiveWire.Web.Discord;

/// <summary>
/// Persists the Discord webhook URL encrypted with Data Protection.
/// The plaintext URL is never returned to clients after save.
/// </summary>
public sealed class DiscordWebhookStore
{
    private const string ProtectorPurpose = "LiveWire.Discord.WebhookUrl.v1";

    private readonly LiveWireDbContext _db;
    private readonly IDataProtector _protector;

    public DiscordWebhookStore(LiveWireDbContext db, IDataProtectionProvider dataProtection)
    {
        _db = db;
        _protector = dataProtection.CreateProtector(ProtectorPurpose);
    }

    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken)
    {
        var row = await _db.DiscordSecrets.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        return row is not null && !string.IsNullOrWhiteSpace(row.EncryptedWebhookUrl);
    }

    public async Task SetWebhookUrlAsync(string webhookUrl, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(webhookUrl)
            || !Uri.TryCreate(webhookUrl.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new ArgumentException("Webhook URL must be an absolute http(s) URL.", nameof(webhookUrl));
        }

        string encrypted = _protector.Protect(webhookUrl.Trim());
        var row = await _db.DiscordSecrets.OrderBy(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            _db.DiscordSecrets.Add(new DiscordSecret
            {
                EncryptedWebhookUrl = encrypted,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            row.EncryptedWebhookUrl = encrypted;
            row.UpdatedAtUtc = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> GetWebhookUrlAsync(CancellationToken cancellationToken)
    {
        var row = await _db.DiscordSecrets.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (row is null || string.IsNullOrWhiteSpace(row.EncryptedWebhookUrl))
        {
            return null;
        }

        try
        {
            return _protector.Unprotect(row.EncryptedWebhookUrl);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Appends ?wait=true (or &amp;wait=true) for Execute Webhook responses that include the message id.</summary>
    public static string WithWaitTrue(string webhookUrl)
    {
        if (webhookUrl.Contains("wait=", StringComparison.OrdinalIgnoreCase))
        {
            return webhookUrl;
        }

        return webhookUrl.Contains('?', StringComparison.Ordinal)
            ? webhookUrl + "&wait=true"
            : webhookUrl + "?wait=true";
    }

    public static string MessageEditUrl(string webhookUrl, string messageId)
    {
        // Strip query string from the base webhook URL before appending /messages/{id}.
        int q = webhookUrl.IndexOf('?', StringComparison.Ordinal);
        string baseUrl = q >= 0 ? webhookUrl[..q] : webhookUrl;
        return baseUrl.TrimEnd('/') + "/messages/" + messageId;
    }
}
