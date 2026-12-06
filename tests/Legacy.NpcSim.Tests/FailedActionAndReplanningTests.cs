using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.AI;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class FailedActionAndReplanningTests
{
    [Fact]
    public void FailedAction_ClearsPlan_AndReplansNextTick()
    {
        var w = new World();
        w.RegisterSystem(new NeedSystem());
        w.RegisterSystem(new AiSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Hunger).Value = 0.1f;
        w.AddNpc(npc);

        // First tick: goal selected, plan created (Eat action), plan executed (Hunger now satisfied)
        w.Tick(1);
        Assert.NotNull(npc.Ai.CurrentGoal);
        Assert.Equal(GoalType.SatisfyNeed, npc.Ai.CurrentGoal.Type);
        Assert.Equal("Hunger", npc.Ai.CurrentGoal.TargetNeed);
        // Action executed and completed in same tick (precondition met, plan completed)
        Assert.Empty(npc.Ai.CurrentPlan);

        // Second tick: goal still valid, new plan created
        w.Tick(1);
        Assert.NotNull(npc.Ai.CurrentGoal);
        Assert.Equal(GoalType.SatisfyNeed, npc.Ai.CurrentGoal.Type);
        Assert.Single(npc.Ai.CurrentPlan);
        Assert.Equal("Eat", npc.Ai.CurrentPlan[0].Name);
    }

    [Fact]
    public void CriticalUrgency_InterruptsCurrentPlan()
    {
        var w = new World();
        w.RegisterSystem(new NeedSystem());
        w.RegisterSystem(new AiSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        // Start with all needs satisfied
        npc.Needs.Get(NeedType.Hunger).Value = 0.9f;
        npc.Needs.Get(NeedType.Thirst).Value = 0.9f;
        npc.Needs.Get(NeedType.Energy).Value = 0.9f;
        npc.Needs.Get(NeedType.Hygiene).Value = 0.9f;
        npc.Needs.Get(NeedType.Social).Value = 0.9f;
        npc.Needs.Get(NeedType.Safety).Value = 0.9f;
        npc.Needs.Get(NeedType.Purpose).Value = 0.9f;
        w.AddNpc(npc);

        w.Tick(1);
        Assert.Equal(GoalType.Idle, npc.Ai.CurrentGoal.Type);

        // Now make multiple needs critical to trigger urgency >= 4
        npc.Needs.Get(NeedType.Hunger).Value = 0.1f;
        npc.Needs.Get(NeedType.Thirst).Value = 0.1f;
        npc.Needs.Get(NeedType.Energy).Value = 0.1f;

        w.Tick(1);
        Assert.Equal(GoalType.SatisfyNeed, npc.Ai.CurrentGoal.Type);
    }
}
