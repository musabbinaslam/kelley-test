using LiveWire.Core;

namespace LiveWire.Core.Tests;

public class SmokeTests
{
    [Fact]
    public void AssemblyMarker_HasExpectedName()
    {
        Assert.Equal("LiveWire.Core", AssemblyMarker.Name);
    }
}
