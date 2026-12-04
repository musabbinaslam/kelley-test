using System.Collections.Generic;
using LiveWire.Core;

namespace LiveWire.Core.Tests;

public class NinjaTraderAppearanceConfigTests
{
    [Fact]
    public void ApplyValidated_RejectsBadHex_KeepsPrevious()
    {
        var previous = NinjaTraderAppearanceConfig.CreateDefaults();
        previous.Ema20Color = "#AABBCC";

        var map = new Dictionary<string, object>
        {
            ["ema20Color"] = "not-a-color",
            ["version"] = 5d
        };

        var next = NinjaTraderAppearanceConfig.ApplyValidated(previous, map);
        Assert.Equal("#AABBCC", next.Ema20Color);
        Assert.Equal(5, next.Version);
    }

    [Fact]
    public void ApplyValidated_RejectsThicknessOutOfRange()
    {
        var previous = NinjaTraderAppearanceConfig.CreateDefaults();
        previous.LineThickness = 2;

        var map = new Dictionary<string, object>
        {
            ["lineThickness"] = 9d
        };

        var next = NinjaTraderAppearanceConfig.ApplyValidated(previous, map);
        Assert.Equal(2, next.LineThickness);
    }

    [Fact]
    public void ApplyValidated_AcceptsValidFields()
    {
        var previous = NinjaTraderAppearanceConfig.CreateDefaults();
        var map = new Dictionary<string, object>
        {
            ["ema20Color"] = "00ff00",
            ["lineThickness"] = 6d,
            ["showArrows"] = false,
            ["bullishArrowColor"] = "#123456",
            ["version"] = 4d
        };

        var next = NinjaTraderAppearanceConfig.ApplyValidated(previous, map);
        Assert.Equal("#00FF00", next.Ema20Color);
        Assert.Equal(6, next.LineThickness);
        Assert.False(next.ShowArrows);
        Assert.Equal("#123456", next.BullishArrowColor);
        Assert.Equal(4, next.Version);
    }
}
