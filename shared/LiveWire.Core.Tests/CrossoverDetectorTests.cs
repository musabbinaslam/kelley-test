using LiveWire.Core;

namespace LiveWire.Core.Tests;

public class CrossoverDetectorTests
{
    private const int Ready = CrossoverDetector.WarmupBars;

    [Fact]
    public void CrossUp_ReturnsBullish()
    {
        // p: 20 below 50 → c: 20 above 50
        var result = CrossoverDetector.Evaluate(
            ema20Prev: 10, ema50Prev: 12,
            ema20Curr: 13, ema50Curr: 12,
            closedBarCount: Ready);

        Assert.Equal(CrossDirection.Bullish, result);
    }

    [Fact]
    public void CrossDown_ReturnsBearish()
    {
        var result = CrossoverDetector.Evaluate(
            ema20Prev: 12, ema50Prev: 10,
            ema20Curr: 9, ema50Curr: 10,
            closedBarCount: Ready);

        Assert.Equal(CrossDirection.Bearish, result);
    }

    [Fact]
    public void TouchWithoutCross_ReturnsNone()
    {
        // Approaches equality but never strictly crosses
        var result = CrossoverDetector.Evaluate(
            ema20Prev: 10, ema50Prev: 12,
            ema20Curr: 12, ema50Curr: 12,
            closedBarCount: Ready);

        Assert.Equal(CrossDirection.None, result);
    }

    [Fact]
    public void EqualValuesBothBars_ReturnsNone()
    {
        var result = CrossoverDetector.Evaluate(
            ema20Prev: 10, ema50Prev: 10,
            ema20Curr: 10, ema50Curr: 10,
            closedBarCount: Ready);

        Assert.Equal(CrossDirection.None, result);
    }

    [Fact]
    public void FlatLines_NoCross_ReturnsNone()
    {
        // 20 stays below 50 on both bars
        var result = CrossoverDetector.Evaluate(
            ema20Prev: 8, ema50Prev: 10,
            ema20Curr: 9, ema50Curr: 11,
            closedBarCount: Ready);

        Assert.Equal(CrossDirection.None, result);
    }

    [Fact]
    public void Warmup_BelowFiftyBars_ReturnsNoneEvenIfCross()
    {
        var result = CrossoverDetector.Evaluate(
            ema20Prev: 10, ema50Prev: 12,
            ema20Curr: 13, ema50Curr: 12,
            closedBarCount: Ready - 1);

        Assert.Equal(CrossDirection.None, result);
    }

    [Fact]
    public void EqualPrevThenStrictAbove_IsBullish()
    {
        // Touch-then-cross: equal on p counts as <= for bullish
        var result = CrossoverDetector.Evaluate(
            ema20Prev: 10, ema50Prev: 10,
            ema20Curr: 11, ema50Curr: 10,
            closedBarCount: Ready);

        Assert.Equal(CrossDirection.Bullish, result);
    }

    [Fact]
    public void EqualPrevThenStrictBelow_IsBearish()
    {
        var result = CrossoverDetector.Evaluate(
            ema20Prev: 10, ema50Prev: 10,
            ema20Curr: 9, ema50Curr: 10,
            closedBarCount: Ready);

        Assert.Equal(CrossDirection.Bearish, result);
    }
}
