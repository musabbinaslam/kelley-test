namespace LiveWire.Web.Models;

/// <summary>
/// Lifecycle of the Discord notification for a stored signal.
/// Phase 2 only sets Pending / SkippedStale; Phase 3 sends and updates.
/// </summary>
public static class DiscordStatus
{
    public const string None = "None";
    public const string Pending = "Pending";
    public const string SkippedStale = "SkippedStale";
    public const string Sent = "Sent";
    public const string Failed = "Failed";
}
