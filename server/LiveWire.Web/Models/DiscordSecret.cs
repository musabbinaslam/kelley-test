namespace LiveWire.Web.Models;

/// <summary>
/// Single-row store for the Discord webhook URL (encrypted in Phase 3).
/// Entity exists now so Phase 3 does not reshuffle the initial migration.
/// </summary>
public sealed class DiscordSecret
{
    public long Id { get; set; }
    public string EncryptedWebhookUrl { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; }
}
