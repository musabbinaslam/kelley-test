using System;
using System.IO;
using System.Threading;
using LiveWire.Core;

namespace LiveWire.Core.Tests;

public class ConfigPollerTests : IDisposable
{
    private readonly string _cachePath;

    public ConfigPollerTests()
    {
        _cachePath = Path.Combine(Path.GetTempPath(), "livewire-config-test-" + Guid.NewGuid().ToString("N") + ".json");
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_cachePath))
            {
                File.Delete(_cachePath);
            }
        }
        catch
        {
            // ignore cleanup failures
        }
    }

    [Fact]
    public void LoadsDefaults_WhenNoCache()
    {
        var fake = new FakeHttpPoster();
        fake.EnqueueFailure();
        using var poller = new ConfigPoller(
            "http://localhost/api/v1/config/ninjatrader",
            "k",
            _cachePath,
            fake,
            _ => { },
            pollSeconds: 60);

        var config = poller.Current;
        Assert.Equal(1, config.Version);
        Assert.True(config.ShowArrows);
        Assert.Equal(2, config.LineThickness);
    }

    [Fact]
    public void LoadsCache_OnStartup()
    {
        File.WriteAllText(_cachePath, "{\"ema20Color\":\"#112233\",\"version\":7,\"lineThickness\":4,\"showArrows\":false}");

        var fake = new FakeHttpPoster();
        fake.EnqueueFailure(); // network down after cache load
        using var poller = new ConfigPoller(
            "http://localhost/api/v1/config/ninjatrader",
            "k",
            _cachePath,
            fake,
            _ => { },
            pollSeconds: 60);

        var config = poller.Current;
        Assert.Equal(7, config.Version);
        Assert.Equal("#112233", config.Ema20Color);
        Assert.Equal(4, config.LineThickness);
        Assert.False(config.ShowArrows);
    }

    [Fact]
    public void SuccessfulPoll_UpdatesConfigAndCache()
    {
        var fake = new FakeHttpPoster();
        fake.EnqueueSuccess(200, "{\"ema50Color\":\"#ABCDEF\",\"version\":3,\"lineThickness\":5}");

        using var poller = new ConfigPoller(
            "http://localhost/api/v1/config/ninjatrader",
            "secret",
            _cachePath,
            fake,
            _ => { },
            pollSeconds: 60);

        Assert.True(SpinWait.SpinUntil(() => poller.Current.Version == 3, TimeSpan.FromSeconds(5)));
        Assert.Equal("#ABCDEF", poller.Current.Ema50Color);
        Assert.Equal(5, poller.Current.LineThickness);
        Assert.True(SpinWait.SpinUntil(
            () => File.Exists(_cachePath) && File.ReadAllText(_cachePath).Contains("version", StringComparison.Ordinal),
            TimeSpan.FromSeconds(3)));
        Assert.True(fake.Calls.Count >= 1);
        Assert.Equal("secret", fake.Calls[0].Headers["X-Api-Key"]);
        Assert.Equal("GET", fake.Calls[0].Method);
    }

    [Fact]
    public void FailedPoll_KeepsLastGood()
    {
        File.WriteAllText(_cachePath, "{\"version\":9,\"ema20Color\":\"#010203\"}");
        var fake = new FakeHttpPoster();
        fake.EnqueueFailure(503, "down");

        using var poller = new ConfigPoller(
            "http://localhost/api/v1/config/ninjatrader",
            "k",
            _cachePath,
            fake,
            _ => { },
            pollSeconds: 60);

        Assert.True(SpinWait.SpinUntil(() => fake.Calls.Count >= 1, TimeSpan.FromSeconds(3)));
        Assert.Equal(9, poller.Current.Version);
        Assert.Equal("#010203", poller.Current.Ema20Color);
    }
}
