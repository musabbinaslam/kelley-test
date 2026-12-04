namespace LiveWire.Web.Discord;

public interface IDiscordWebhookClient
{
    Task<DiscordHttpResult> PostAsync(string url, object payload, CancellationToken cancellationToken);
    Task<DiscordHttpResult> PatchAsync(string url, object payload, CancellationToken cancellationToken);
}

public sealed class DiscordHttpResult
{
    public int StatusCode { get; init; }
    public string Body { get; init; } = string.Empty;
    public bool Success => StatusCode >= 200 && StatusCode <= 299;
    public TimeSpan? RetryAfter { get; init; }
}

public sealed class DiscordWebhookClient : IDiscordWebhookClient
{
    private readonly HttpClient _http;

    public DiscordWebhookClient(HttpClient http)
    {
        _http = http;
    }

    public Task<DiscordHttpResult> PostAsync(string url, object payload, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Post, url, payload, cancellationToken);

    public Task<DiscordHttpResult> PatchAsync(string url, object payload, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Patch, url, payload, cancellationToken);

    private async Task<DiscordHttpResult> SendAsync(
        HttpMethod method,
        string url,
        object payload,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url)
        {
            Content = JsonContent.Create(payload)
        };

        using HttpResponseMessage response = await _http.SendAsync(request, cancellationToken);
        string body = await response.Content.ReadAsStringAsync(cancellationToken);

        TimeSpan? retryAfter = null;
        if ((int)response.StatusCode == 429)
        {
            if (response.Headers.RetryAfter?.Delta is TimeSpan delta)
            {
                retryAfter = delta;
            }
            else if (response.Headers.TryGetValues("Retry-After", out var values)
                     && double.TryParse(values.FirstOrDefault(), out double seconds))
            {
                retryAfter = TimeSpan.FromSeconds(seconds);
            }
            else
            {
                retryAfter = TimeSpan.FromSeconds(5);
            }
        }

        return new DiscordHttpResult
        {
            StatusCode = (int)response.StatusCode,
            Body = body,
            RetryAfter = retryAfter
        };
    }
}
