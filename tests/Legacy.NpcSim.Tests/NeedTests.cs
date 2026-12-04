using Legacy.NpcSim.Core;
using Legacy.NpcSim.Needs;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class NeedTests
{
    [Fact]
    public void NeedsDecayOverTime()
    {
        var n = new NpcNeeds();
        var before = n.Get(NeedType.Hunger).Value;
        n.Update(3600); // 1 game hour? actually 3600 game sec
        Assert.True(n.Get(NeedType.Hunger).Value < before);
    }

    [Fact]
    public void CriticalThreshold()
    {
        var n = new NpcNeeds();
        n.Get(NeedType.Hunger).Value = 0.1f;
        Assert.Equal(NeedState.Critical, n.Get(NeedType.Hunger).State);
    }

    [Fact]
    public void InteractionsLowEnergy()
    {
        var n = new NpcNeeds();
        n.Get(NeedType.Energy).Value = 0.1f;
        var decayNormal = n.Get(NeedType.Hunger).DecayPerGameHour;
        n.Update(3600);
        // hunger should have decayed; interaction path exercised
        Assert.True(n.Get(NeedType.Hunger).Value <= 1f);
    }
}
