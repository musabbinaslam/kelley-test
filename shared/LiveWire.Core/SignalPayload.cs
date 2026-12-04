using System;

namespace LiveWire.Core
{
    /// <summary>
    /// Exact JSON body every indicator POSTs to /api/v1/signals (camelCase via FlatJson).
    /// </summary>
    public sealed class SignalPayload
    {
        public string Platform { get; set; }
        public string Symbol { get; set; }
        public string Timeframe { get; set; }
        public string Direction { get; set; }
        public double Price { get; set; }
        public double Ema20 { get; set; }
        public double Ema50 { get; set; }
        public DateTime BarTimeUtc { get; set; }
        public DateTime SentAtUtc { get; set; }
        public string IndicatorVersion { get; set; }

        public SignalPayload()
        {
            Platform = string.Empty;
            Symbol = string.Empty;
            Timeframe = string.Empty;
            Direction = string.Empty;
            IndicatorVersion = "1.0.0";
        }

        /// <summary>Maps CrossDirection to the wire values "bullish" / "bearish".</summary>
        public static string DirectionFromCross(CrossDirection cross)
        {
            if (cross == CrossDirection.Bullish)
            {
                return "bullish";
            }

            if (cross == CrossDirection.Bearish)
            {
                return "bearish";
            }

            return string.Empty;
        }
    }
}
