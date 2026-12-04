using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LiveWire.Core
{
    /// <summary>
    /// Bounded background queue for signal POSTs.
    /// Enqueue returns immediately and never throws into the chart thread.
    /// </summary>
    public sealed class SignalSender : IDisposable
    {
        public const int MaxQueueLength = 100;
        public const int RequestTimeoutMs = 5000;

        private static readonly int[] RetryDelaysMs = { 2000, 5000, 15000 };

        private readonly string _url;
        private readonly string _apiKey;
        private readonly IHttpPoster _poster;
        private readonly Action<string> _log;
        private readonly BlockingCollection<SignalPayload> _queue;
        private readonly CancellationTokenSource _cts;
        private readonly Task _worker;
        private bool _disposed;

        public SignalSender(string url, string apiKey, IHttpPoster poster, Action<string> log)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("API URL is required.", nameof(url));
            }

            _url = url;
            _apiKey = apiKey ?? string.Empty;
            _poster = poster ?? throw new ArgumentNullException(nameof(poster));
            _log = log ?? (msg => { });
            _queue = new BlockingCollection<SignalPayload>(MaxQueueLength);
            _cts = new CancellationTokenSource();
            _worker = Task.Factory.StartNew(
                () => DrainLoop(_cts.Token),
                _cts.Token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        /// <summary>
        /// Copy the payload and queue it. Drops when the queue is full. Never throws.
        /// </summary>
        public void Enqueue(SignalPayload payload)
        {
            if (_disposed || payload == null)
            {
                return;
            }

            try
            {
                var copy = Clone(payload);
                if (!_queue.TryAdd(copy))
                {
                    _log("LiveWire SignalSender: queue full (max " + MaxQueueLength + "); dropping signal.");
                }
            }
            catch (Exception ex)
            {
                // Chart thread must never see network/queue failures.
                _log("LiveWire SignalSender: enqueue failed: " + ex.Message);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                _cts.Cancel();
                _queue.CompleteAdding();
            }
            catch
            {
                // Ignore shutdown races.
            }

            try
            {
                _worker.Wait(TimeSpan.FromSeconds(2));
            }
            catch
            {
                // Worker may already be cancelled.
            }

            _queue.Dispose();
            _cts.Dispose();
        }

        private void DrainLoop(CancellationToken token)
        {
            try
            {
                foreach (SignalPayload payload in _queue.GetConsumingEnumerable(token))
                {
                    SendWithRetries(payload, token);
                }
            }
            catch (OperationCanceledException)
            {
                // Expected on dispose.
            }
            catch (Exception ex)
            {
                _log("LiveWire SignalSender: worker stopped: " + ex.Message);
            }
        }

        private void SendWithRetries(SignalPayload payload, CancellationToken token)
        {
            string body;
            try
            {
                body = FlatJson.SerializeSignal(payload);
            }
            catch (Exception ex)
            {
                _log("LiveWire SignalSender: serialize failed: " + ex.Message);
                return;
            }

            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Content-Type", "application/json" },
                { "X-Api-Key", _apiKey }
            };

            // Initial attempt + three backoff retries (2s, 5s, 15s), then drop.
            int attempt = 0;
            while (true)
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                attempt++;
                HttpPosterResult result;
                try
                {
                    result = _poster.SendAsync("POST", _url, body, headers, RequestTimeoutMs, token)
                        .GetAwaiter()
                        .GetResult();
                }
                catch (Exception ex)
                {
                    result = new HttpPosterResult
                    {
                        Success = false,
                        ErrorMessage = ex.Message
                    };
                }

                if (result != null && result.Success)
                {
                    _log("LiveWire SignalSender: posted " + payload.Direction + " " + payload.Symbol + " OK.");
                    return;
                }

                string err = result != null && !string.IsNullOrEmpty(result.ErrorMessage)
                    ? result.ErrorMessage
                    : (result != null ? ("HTTP " + result.StatusCode) : "unknown error");

                int retryIndex = attempt - 1;
                if (retryIndex >= RetryDelaysMs.Length)
                {
                    _log("LiveWire SignalSender: giving up after retries: " + err);
                    return;
                }

                int delay = RetryDelaysMs[retryIndex];
                _log("LiveWire SignalSender: attempt " + attempt + " failed (" + err + "); retry in " + delay + "ms.");
                try
                {
                    Task.Delay(delay, token).GetAwaiter().GetResult();
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        private static SignalPayload Clone(SignalPayload source)
        {
            return new SignalPayload
            {
                Platform = source.Platform,
                Symbol = source.Symbol,
                Timeframe = source.Timeframe,
                Direction = source.Direction,
                Price = source.Price,
                Ema20 = source.Ema20,
                Ema50 = source.Ema50,
                BarTimeUtc = source.BarTimeUtc,
                SentAtUtc = source.SentAtUtc,
                IndicatorVersion = source.IndicatorVersion
            };
        }
    }
}
