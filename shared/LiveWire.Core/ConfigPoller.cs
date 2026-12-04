using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LiveWire.Core
{
    /// <summary>
    /// Polls the NinjaTrader remote-config URL on a background task.
    /// Loads last-good cache on start; keeps last good on failure.
    /// The poller only updates a volatile config snapshot — it never touches chart objects.
    /// </summary>
    public sealed class ConfigPoller : IDisposable
    {
        public const int DefaultPollSeconds = 30;

        private readonly string _url;
        private readonly string _apiKey;
        private readonly string _cacheFilePath;
        private readonly IHttpPoster _poster;
        private readonly Action<string> _log;
        private readonly int _pollSeconds;
        private readonly object _gate = new object();
        private readonly CancellationTokenSource _cts;
        private readonly Task _worker;

        private NinjaTraderAppearanceConfig _current;
        private bool _disposed;

        public ConfigPoller(
            string url,
            string apiKey,
            string cacheFilePath,
            IHttpPoster poster,
            Action<string> log,
            int pollSeconds = DefaultPollSeconds)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("Config URL is required.", nameof(url));
            }

            if (string.IsNullOrWhiteSpace(cacheFilePath))
            {
                throw new ArgumentException("Cache file path is required.", nameof(cacheFilePath));
            }

            _url = url;
            _apiKey = apiKey ?? string.Empty;
            _cacheFilePath = cacheFilePath;
            _poster = poster ?? throw new ArgumentNullException(nameof(poster));
            _log = log ?? (msg => { });
            _pollSeconds = pollSeconds > 0 ? pollSeconds : DefaultPollSeconds;
            _current = LoadCacheOrDefaults();
            _cts = new CancellationTokenSource();
            _worker = Task.Factory.StartNew(
                () => PollLoop(_cts.Token),
                _cts.Token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        /// <summary>Thread-safe snapshot of the last good config.</summary>
        public NinjaTraderAppearanceConfig Current
        {
            get
            {
                lock (_gate)
                {
                    return NinjaTraderAppearanceConfig.Clone(_current);
                }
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
            }
            catch
            {
                // Ignore.
            }

            try
            {
                _worker.Wait(TimeSpan.FromSeconds(2));
            }
            catch
            {
                // Ignore cancel races.
            }

            _cts.Dispose();
        }

        private void PollLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    RefreshOnce(token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _log("LiveWire ConfigPoller: poll error: " + ex.Message);
                }

                int delaySeconds;
                lock (_gate)
                {
                    delaySeconds = _current.PollSeconds > 0 ? _current.PollSeconds : _pollSeconds;
                }

                try
                {
                    Task.Delay(TimeSpan.FromSeconds(delaySeconds), token).GetAwaiter().GetResult();
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        private void RefreshOnce(CancellationToken token)
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "X-Api-Key", _apiKey }
            };

            HttpPosterResult result = _poster.SendAsync(
                    "GET",
                    _url,
                    null,
                    headers,
                    SignalSender.RequestTimeoutMs,
                    token)
                .GetAwaiter()
                .GetResult();

            if (result == null || !result.Success || string.IsNullOrWhiteSpace(result.Body))
            {
                string err = result != null && !string.IsNullOrEmpty(result.ErrorMessage)
                    ? result.ErrorMessage
                    : (result != null ? ("HTTP " + result.StatusCode) : "empty response");
                _log("LiveWire ConfigPoller: keep last-good config (" + err + ").");
                return;
            }

            Dictionary<string, object> map;
            if (!FlatJson.TryParseObject(result.Body, out map))
            {
                _log("LiveWire ConfigPoller: malformed JSON; keeping last-good config.");
                return;
            }

            NinjaTraderAppearanceConfig previous;
            lock (_gate)
            {
                previous = _current;
            }

            NinjaTraderAppearanceConfig next = NinjaTraderAppearanceConfig.ApplyValidated(previous, map);
            lock (_gate)
            {
                _current = next;
            }

            TryWriteCache(result.Body);
            _log("LiveWire ConfigPoller: config refreshed (version " + next.Version + ").");
        }

        private NinjaTraderAppearanceConfig LoadCacheOrDefaults()
        {
            try
            {
                if (File.Exists(_cacheFilePath))
                {
                    string json = File.ReadAllText(_cacheFilePath, Encoding.UTF8);
                    Dictionary<string, object> map;
                    if (FlatJson.TryParseObject(json, out map))
                    {
                        var loaded = NinjaTraderAppearanceConfig.ApplyValidated(
                            NinjaTraderAppearanceConfig.CreateDefaults(),
                            map);
                        _log("LiveWire ConfigPoller: loaded cache " + _cacheFilePath + ".");
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                _log("LiveWire ConfigPoller: cache load failed: " + ex.Message);
            }

            return NinjaTraderAppearanceConfig.CreateDefaults();
        }

        private void TryWriteCache(string jsonBody)
        {
            try
            {
                string directory = Path.GetDirectoryName(_cacheFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(_cacheFilePath, jsonBody, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _log("LiveWire ConfigPoller: cache write failed: " + ex.Message);
            }
        }
    }
}
