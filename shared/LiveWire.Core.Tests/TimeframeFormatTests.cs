using LiveWire.Core;

namespace LiveWire.Core.Tests;

public class TimeframeFormatTests
{
    [Theory]
    [InlineData(1, 'm', "1m")]
    [InlineData(15, 'm', "15m")]
    [InlineData(500, 't', "500t")]
    [InlineData(1, 'D', "1D")]
    public void Format_Valid_ReturnsNormalised(int value, char unit, string expected)
    {
        Assert.Equal(expected, TimeframeFormat.Format(value, unit));
    }

    [Fact]
    public void Format_InvalidUnit_ReturnsNull()
    {
        Assert.Null(TimeframeFormat.Format(1, 'x'));
    }

    [Fact]
    public void Format_NonPositive_ReturnsNull()
    {
        Assert.Null(TimeframeFormat.Format(0, 'm'));
        Assert.Null(TimeframeFormat.Format(-1, 'm'));
    }

    [Theory]
    [InlineData("1m", "1m")]
    [InlineData(" 15m ", "15m")]
    [InlineData("500t", "500t")]
    public void TryNormalize_Valid_Succeeds(string input, string expected)
    {
        Assert.True(TimeframeFormat.TryNormalize(input, out var normalised));
        Assert.Equal(expected, normalised);
    }

    [Theory]
    [InlineData("")]
    [InlineData("m")]
    [InlineData("1x")]
    [InlineData("0m")]
    [InlineData("1.5m")]
    public void TryNormalize_Invalid_Fails(string input)
    {
        Assert.False(TimeframeFormat.TryNormalize(input, out _));
    }
}
