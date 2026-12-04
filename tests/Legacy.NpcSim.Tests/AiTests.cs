using Legacy.NpcSim;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class AiTests
{
    [Fact]
    public void UtilitySelectsCriticalNeed()
    {
        var npc = new NpcRecord(new Identity.NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Hunger).Value = 0.1f;
        var g = UtilityGoalSelector.Select(npc);
        Assert.Equal(GoalType.SatisfyNeed, g.Type);
        Assert.Equal("Hunger", g.TargetNeed);
    }

    [Fact]
    public void GoapPlanCreated()
    {
        var npc = new NpcRecord(new Identity.NpcIdentity(NpcId.New()));
        var g = new Goal { Type = GoalType.SatisfyNeed, TargetNeed = "Hunger" };
        var plan = GoapPlanner.Plan(g, npc);
        Assert.Single(plan);
    }

    [Fact]
    public void DeterministicGoalSelection()
    {
        var npc = new NpcRecord(new Identity.NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Hunger).Value = 0.1f;
        var g1 = UtilityGoalSelector.Select(npc);
        var g2 = UtilityGoalSelector.Select(npc);
        Assert.Equal(g1.Type, g2.Type);
        Assert.Equal(g1.TargetNeed, g2.TargetNeed);
    }
}
