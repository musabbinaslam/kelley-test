using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LiveWire.Core
{
    /// <summary>
    /// Tiny HTTP seam so SignalSender/ConfigPoller can be unit-tested without the network,
    /// and so we can swap implementations if NinjaTrader later proves System.Net.Http is available.
    /// Default production impl: <see cref="HttpWebRequestPoster"/> (System.dll only).
    /// </summary>
    public interface IHttpPoster
    {
        Task<HttpPosterResult> SendAsync(
            string method,
            string url,
            string body,
            IDictionary<string, string> headers,
            int timeoutMilliseconds,
            CancellationToken cancellationToken);
    }

    public sealed class HttpPosterResult
    {
        public int StatusCode { get; set; }
        public string Body { get; set; }
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }

        public HttpPosterResult()
        {
            Body = string.Empty;
            ErrorMessage = string.Empty;
        }
    }
}
