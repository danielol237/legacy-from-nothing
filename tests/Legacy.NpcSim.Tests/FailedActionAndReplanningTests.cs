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
        // Set hunger to critical so Eat action is planned
        npc.Needs.Get(NeedType.Hunger).Value = 0.1f;
        w.AddNpc(npc);

        // First tick: goal selected, plan created (Eat action)
        w.Tick(1);
        Assert.NotNull(npc.Ai.CurrentGoal);
        Assert.Equal(GoalType.SatisfyNeed, npc.Ai.CurrentGoal.Type);
        Assert.Equal("Hunger", npc.Ai.CurrentGoal.TargetNeed);
        Assert.Single(npc.Ai.CurrentPlan);
        Assert.Equal("Eat", npc.Ai.CurrentPlan[0].Name);

        // Manually make Eat action fail by setting hunger to non-critical before next tick
        // Actually, the precondition checks at execution time. Let's simulate a custom action that fails.
        npc.Ai.ClearPlan();
        npc.Ai.CurrentPlan.Add(new PlanAction
        {
            Name = "FailingAction",
            Cost = 1f,
            Precondition = (world, n) => false, // always fails
            Effect = (world, n) => { }
        });
        npc.Ai.CurrentGoal = new Goal { Type = GoalType.SatisfyNeed, TargetNeed = "Hunger" };

        // Tick: action fails, plan cleared
        w.Tick(1);
        // PlanFailed is set then ClearPlan() keeps it true (ClearPlan no longer resets PlanFailed)
        Assert.True(npc.Ai.PlanFailed);
        Assert.Empty(npc.Ai.CurrentPlan);

        // Next tick: clear goal to trigger replan
        npc.Ai.CurrentGoal = null;
        w.Tick(1);
        Assert.False(npc.Ai.PlanFailed);
        // Plan was created and completed in same tick
        Assert.Empty(npc.Ai.CurrentPlan);
    }

    [Fact]
    public void CriticalUrgency_InterruptsCurrentPlan()
    {
        var w = new World();
        w.RegisterSystem(new NeedSystem());
        w.RegisterSystem(new AiSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        // Start with a schedule goal (low urgency)
        npc.Needs.Get(NeedType.Hunger).Value = 0.9f;
        npc.Needs.Get(NeedType.Thirst).Value = 0.9f;
        npc.Needs.Get(NeedType.Energy).Value = 0.9f;
        npc.Needs.Get(NeedType.Hygiene).Value = 0.9f;
        npc.Needs.Get(NeedType.Social).Value = 0.9f;
        npc.Needs.Get(NeedType.Safety).Value = 0.9f;
        npc.Needs.Get(NeedType.Purpose).Value = 0.9f;
        w.AddNpc(npc);

        w.Tick(1);
        Assert.Equal(GoalType.FollowSchedule, npc.Ai.CurrentGoal.Type);

        // Now make multiple needs critical to trigger urgency >= 4
        npc.Needs.Get(NeedType.Hunger).Value = 0.1f;
        npc.Needs.Get(NeedType.Thirst).Value = 0.1f;
        npc.Needs.Get(NeedType.Energy).Value = 0.1f;

        w.Tick(1);
        // Should have switched to SatisfyNeed
        Assert.Equal(GoalType.SatisfyNeed, npc.Ai.CurrentGoal.Type);
    }
}
