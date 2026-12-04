using System.Threading.Channels;

namespace LiveWire.Web.Discord;

public sealed class DiscordJobQueue
{
    private readonly Channel<DiscordJob> _channel = Channel.CreateUnbounded<DiscordJob>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public void Enqueue(DiscordJob job)
    {
        // TryWrite on unbounded channel should not fail; ignore if completed during shutdown.
        _channel.Writer.TryWrite(job);
    }

    public IAsyncEnumerable<DiscordJob> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
