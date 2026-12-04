using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LiveWire.Core;

namespace LiveWire.Core.Tests;

/// <summary>Test double that records calls and returns scripted results.</summary>
internal sealed class FakeHttpPoster : IHttpPoster
{
    private readonly Queue<HttpPosterResult> _results = new();
    private readonly object _gate = new();

    public List<(string Method, string Url, string? Body, IDictionary<string, string> Headers)> Calls { get; } = new();

    public int DelayMs { get; set; }

    public void EnqueueResult(HttpPosterResult result)
    {
        lock (_gate)
        {
            _results.Enqueue(result);
        }
    }

    public void EnqueueSuccess(int statusCode = 201, string body = "")
    {
        EnqueueResult(new HttpPosterResult
        {
            Success = true,
            StatusCode = statusCode,
            Body = body
        });
    }

    public void EnqueueFailure(int statusCode = 500, string error = "fail")
    {
        EnqueueResult(new HttpPosterResult
        {
            Success = false,
            StatusCode = statusCode,
            ErrorMessage = error
        });
    }

    public async Task<HttpPosterResult> SendAsync(
        string method,
        string url,
        string body,
        IDictionary<string, string> headers,
        int timeoutMilliseconds,
        CancellationToken cancellationToken)
    {
        if (DelayMs > 0)
        {
            await Task.Delay(DelayMs, cancellationToken);
        }

        var headerCopy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (headers != null)
        {
            foreach (var pair in headers)
            {
                headerCopy[pair.Key] = pair.Value;
            }
        }

        lock (_gate)
        {
            Calls.Add((method, url, body, headerCopy));
            if (_results.Count > 0)
            {
                return _results.Dequeue();
            }
        }

        return new HttpPosterResult
        {
            Success = false,
            ErrorMessage = "no scripted result"
        };
    }
}
