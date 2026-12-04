using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LiveWire.Core
{
    /// <summary>
    /// HttpWebRequest-based poster. Lives in System.dll — no extra assembly for NinjaTrader.
    /// VERIFY later on Windows whether System.Net.Http is already referenced; only then consider HttpClient.
    /// </summary>
    public sealed class HttpWebRequestPoster : IHttpPoster
    {
        public Task<HttpPosterResult> SendAsync(
            string method,
            string url,
            string body,
            IDictionary<string, string> headers,
            int timeoutMilliseconds,
            CancellationToken cancellationToken)
        {
            return Task.Run(() => Send(method, url, body, headers, timeoutMilliseconds, cancellationToken), cancellationToken);
        }

        private static HttpPosterResult Send(
            string method,
            string url,
            string body,
            IDictionary<string, string> headers,
            int timeoutMilliseconds,
            CancellationToken cancellationToken)
        {
            var result = new HttpPosterResult();
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = method;
                request.Timeout = timeoutMilliseconds;
                request.ReadWriteTimeout = timeoutMilliseconds;

                if (headers != null)
                {
                    foreach (KeyValuePair<string, string> pair in headers)
                    {
                        // Content-Type must go on the ContentType property for HttpWebRequest.
                        if (string.Equals(pair.Key, "Content-Type", StringComparison.OrdinalIgnoreCase))
                        {
                            request.ContentType = pair.Value;
                        }
                        else
                        {
                            request.Headers[pair.Key] = pair.Value;
                        }
                    }
                }

                if (body != null && !string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(body);
                    request.ContentLength = bytes.Length;
                    using (Stream stream = request.GetRequestStream())
                    {
                        stream.Write(bytes, 0, bytes.Length);
                    }
                }

                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    result.StatusCode = (int)response.StatusCode;
                    using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    {
                        result.Body = reader.ReadToEnd();
                    }

                    result.Success = result.StatusCode >= 200 && result.StatusCode <= 299;
                    return result;
                }
            }
            catch (WebException ex)
            {
                var httpResponse = ex.Response as HttpWebResponse;
                if (httpResponse != null)
                {
                    result.StatusCode = (int)httpResponse.StatusCode;
                    try
                    {
                        using (var reader = new StreamReader(httpResponse.GetResponseStream(), Encoding.UTF8))
                        {
                            result.Body = reader.ReadToEnd();
                        }
                    }
                    catch
                    {
                        // Ignore body read failures on error responses.
                    }
                }

                result.Success = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }
    }
}
