using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class WorldClockTests
{
    [Fact]
    public void TwentyFourInGameHoursPerRealHour()
    {
        var c = new WorldClock();
        c.Advance(3600.0); // 1 real hour
        Assert.Equal(24 * 3600.0, c.GameTimeSeconds, 6);
        Assert.Equal(3600.0, c.RealTimeSeconds, 6);
    }

    [Fact]
    public void NegativeDeltaThrows()
    {
        var c = new WorldClock();
        Assert.Throws<ArgumentOutOfRangeException>(() => c.Advance(-1));
    }
}
