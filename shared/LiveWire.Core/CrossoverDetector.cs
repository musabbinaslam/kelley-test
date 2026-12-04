namespace LiveWire.Core
{
    /// <summary>
    /// Result of comparing two closed bars' EMA values.
    /// </summary>
    public enum CrossDirection
    {
        None = 0,
        Bullish = 1,
        Bearish = 2
    }

    /// <summary>
    /// Pure bar-close crossover rules shared by every platform indicator.
    /// No platform types — unit-tested in isolation.
    /// </summary>
    public static class CrossoverDetector
    {
        /// <summary>EMA(50) needs 50 closed bars before a signal is allowed.</summary>
        public const int WarmupBars = 50;

        /// <summary>
        /// Evaluate a confirmed cross on closed bar <paramref name="c"/> against the previous closed bar <paramref name="p"/>.
        /// The forming (live) bar must never be passed in — callers enforce that.
        /// </summary>
        /// <param name="ema20Prev">EMA 20 on previous closed bar (p).</param>
        /// <param name="ema50Prev">EMA 50 on previous closed bar (p).</param>
        /// <param name="ema20Curr">EMA 20 on current closed bar (c).</param>
        /// <param name="ema50Curr">EMA 50 on current closed bar (c).</param>
        /// <param name="closedBarCount">How many fully closed bars exist (must be &gt;= 50).</param>
        public static CrossDirection Evaluate(
            double ema20Prev,
            double ema50Prev,
            double ema20Curr,
            double ema50Curr,
            int closedBarCount)
        {
            if (closedBarCount < WarmupBars)
            {
                return CrossDirection.None;
            }

            // Bullish: 20 was at/below 50, then closed strictly above 50.
            if (ema20Prev <= ema50Prev && ema20Curr > ema50Curr)
            {
                return CrossDirection.Bullish;
            }

            // Bearish: 20 was at/above 50, then closed strictly below 50.
            if (ema20Prev >= ema50Prev && ema20Curr < ema50Curr)
            {
                return CrossDirection.Bearish;
            }

            return CrossDirection.None;
        }
    }
}
