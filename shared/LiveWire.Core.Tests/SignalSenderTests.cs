using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LiveWire.Core;

namespace LiveWire.Core.Tests;

public class SignalSenderTests
{
    private static SignalPayload Sample()
    {
        return new SignalPayload
        {
            Platform = "NinjaTrader",
            Symbol = "ES",
            Timeframe = "1m",
            Direction = "bullish",
            Price = 100,
            Ema20 = 99,
            Ema50 = 98,
            BarTimeUtc = new DateTime(2026, 12, 5, 14, 31, 0, DateTimeKind.Utc),
            SentAtUtc = new DateTime(2026, 12, 5, 14, 31, 1, DateTimeKind.Utc),
            IndicatorVersion = "1.0.0"
        };
    }

    [Fact]
    public void Enqueue_PostsJsonWithApiKey()
    {
        var fake = new FakeHttpPoster();
        fake.EnqueueSuccess();
        using var sender = new SignalSender("http://localhost/api/v1/signals", "secret-key", fake, _ => { });

        sender.Enqueue(Sample());

        Assert.True(SpinWait.SpinUntil(() => fake.Calls.Count >= 1, TimeSpan.FromSeconds(3)));
        var call = fake.Calls[0];
        Assert.Equal("POST", call.Method);
        Assert.Contains("\"platform\":\"NinjaTrader\"", call.Body);
        Assert.Equal("secret-key", call.Headers["X-Api-Key"]);
        Assert.Equal("application/json", call.Headers["Content-Type"]);
    }

    [Fact]
    public void Enqueue_NeverThrows_WhenPosterThrows()
    {
        var throwing = new ThrowingPoster();
        using var sender = new SignalSender("http://localhost/api/v1/signals", "k", throwing, _ => { });

        var ex = Record.Exception(() => sender.Enqueue(Sample()));
        Assert.Null(ex);
    }

    [Fact]
    public void Retries_ThenSucceeds()
    {
        var fake = new FakeHttpPoster();
        fake.EnqueueFailure();
        fake.EnqueueSuccess();

        // Use a custom sender path: we can't easily shorten backoff without changing production code.
        // Verify at least that after a failure a second attempt is made (first retry delay is 2s).
        using var sender = new SignalSender("http://localhost/api/v1/signals", "k", fake, _ => { });
        sender.Enqueue(Sample());

        Assert.True(SpinWait.SpinUntil(() => fake.Calls.Count >= 2, TimeSpan.FromSeconds(8)));
        Assert.True(fake.Calls.Count >= 2);
    }

    private sealed class ThrowingPoster : IHttpPoster
    {
        public Task<HttpPosterResult> SendAsync(
            string method,
            string url,
            string body,
            IDictionary<string, string> headers,
            int timeoutMilliseconds,
            CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("boom");
        }
    }
}
