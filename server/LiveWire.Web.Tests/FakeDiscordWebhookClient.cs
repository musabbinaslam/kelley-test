using System.Collections.Concurrent;
using LiveWire.Web.Discord;

namespace LiveWire.Web.Tests;

public sealed class FakeDiscordWebhookClient : IDiscordWebhookClient
{
    private readonly ConcurrentQueue<DiscordCall> _calls = new();

    public IReadOnlyList<DiscordCall> Calls => _calls.ToArray();

    public string NextMessageId { get; set; } = "discord-msg-1";
    public int PostStatusCode { get; set; } = 200;
    public int PatchStatusCode { get; set; } = 200;

    public Task<DiscordHttpResult> PostAsync(string url, object payload, CancellationToken cancellationToken)
    {
        _calls.Enqueue(new DiscordCall("POST", url, payload));
        return Task.FromResult(new DiscordHttpResult
        {
            StatusCode = PostStatusCode,
            Body = PostStatusCode >= 200 && PostStatusCode < 300
                ? "{\"id\":\"" + NextMessageId + "\"}"
                : "{}"
        });
    }

    public Task<DiscordHttpResult> PatchAsync(string url, object payload, CancellationToken cancellationToken)
    {
        _calls.Enqueue(new DiscordCall("PATCH", url, payload));
        return Task.FromResult(new DiscordHttpResult
        {
            StatusCode = PatchStatusCode,
            Body = "{}"
        });
    }

    public sealed record DiscordCall(string Method, string Url, object Payload);
}
