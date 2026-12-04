using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class WorldClockEdgeTests
{
    [Fact]
    public void FractionalAccumulationNoDrift()
    {
        var c = new WorldClock();
        for (int i = 0; i < 1000; i++) c.Advance(0.001);
        Assert.Equal(1.0, c.RealTimeSeconds, 9);
        Assert.Equal(24.0, c.GameTimeSeconds, 9);
    }

    [Fact]
    public void NanThrows() => Assert.Throws<ArgumentOutOfRangeException>(() => new WorldClock().Advance(double.NaN));

    [Fact]
    public void InfinityThrows() => Assert.Throws<ArgumentOutOfRangeException>(() => new WorldClock().Advance(double.PositiveInfinity));

    [Fact]
    public void NegativeThrows() => Assert.Throws<ArgumentOutOfRangeException>(() => new WorldClock().Advance(-0.1));

    [Fact]
    public void ZeroAllowed()
    {
        var c = new WorldClock();
        c.Advance(0);
        Assert.Equal(0, c.GameTimeSeconds);
    }
}
