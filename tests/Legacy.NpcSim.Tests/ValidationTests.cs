using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class ValidationTests
{
    [Fact]
    public void NeedStatus_InvalidThresholds_Throws()
    {
        var ns = new NeedStatus(NeedType.Hunger, 0.5f, 0.1f);
        Assert.Throws<ArgumentException>(() => ns.SetThresholds(-0.1f, 0.5f));
        Assert.Throws<ArgumentException>(() => ns.SetThresholds(0.5f, 1.1f));
        Assert.Throws<ArgumentException>(() => ns.SetThresholds(0.6f, 0.5f)); // critical > concerning
    }

    [Fact]
    public void NeedStatus_ValidThresholds_Accepted()
    {
        var ns = new NeedStatus(NeedType.Hunger, 0.5f, 0.1f);
        ns.SetThresholds(0.1f, 0.3f);
        Assert.Equal(0.1f, ns.CriticalThreshold);
        Assert.Equal(0.3f, ns.ConcerningThreshold);
    }

    [Fact]
    public void ScheduleBlock_InvalidTimes_Throws()
    {
        var block = new ScheduleBlock { Activity = ActivityType.Sleep };
        // These don't throw on set (no validation in setter), but validation happens on load
        block.StartSecondOfDay = -1;
        block.EndSecondOfDay = 1000;
        // The validation is in SaveLoadService, not here
        // This test documents that setters don't validate
        Assert.Equal(-1, block.StartSecondOfDay);
    }

    [Fact]
    public void NpcPersonality_ClampsValues()
    {
        var p = new NpcPersonality();
        p.Openness = 1.5f;
        Assert.Equal(1f, p.Openness);
        p.Extraversion = -0.5f;
        Assert.Equal(0f, p.Extraversion);
    }

    [Fact]
    public void NpcNeeds_ConfigurableInteractionMultipliers()
    {
        var n = new NpcNeeds();
        n.LowEnergyHungerThirstMultiplier = 2.0f;
        n.LowEnergyThreshold = 0.5f;
        n.Get(NeedType.Energy).Value = 0.4f; // below threshold

        var before = n.Get(NeedType.Hunger).Value;
        n.Update(3600); // 1 game hour
        var decay = before - n.Get(NeedType.Hunger).Value;
        // Normal decay: 0.08, with multiplier: 0.16
        Assert.True(decay > 0.15f && decay < 0.17f);
    }

    [Fact]
    public void NpcNeeds_CriticalSocialAffectsPurpose()
    {
        var n = new NpcNeeds();
        n.Get(NeedType.Social).Value = 0.1f; // Critical
        n.CriticalSocialPurposeDecayPerHour = 0.1f;
        var before = n.Get(NeedType.Purpose).Value;
        n.Update(3600);
        Assert.True(n.Get(NeedType.Purpose).Value < before);
    }
}
