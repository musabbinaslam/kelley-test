namespace LiveWire.Web.Discord;

public enum DiscordJobKind
{
    SendSignal = 1,
    ResyncSignal = 2,
    TestEmbed = 3
}

public sealed record DiscordJob(DiscordJobKind Kind, long? SignalId);
