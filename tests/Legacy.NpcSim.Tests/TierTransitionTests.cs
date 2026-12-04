using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.AI;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class TierTransitionTests
{
    [Fact]
    public void DistantNPC_NeedsStillProgress()
    {
        var w = new World();
        w.RegisterSystem(new NeedSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New())) { Tier = SimulationTier.Distant };
        var before = npc.Needs.Get(NeedType.Hunger).Value;
        w.AddNpc(npc);

        w.Tick(3600); // 1 real hour = 24 game hours
        Assert.True(npc.Needs.Get(NeedType.Hunger).Value < before);
    }

    [Fact]
    public void DistantNPC_ScheduleAndAISkipped()
    {
        var w = new World();
        w.RegisterSystem(new ScheduleSystem());
        w.RegisterSystem(new AiSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New())) { Tier = SimulationTier.Distant };
        npc.Schedule.DailyRoutine.Add(new ScheduleBlock { Activity = ActivityType.Work, StartSecondOfDay = 0, EndSecondOfDay = 86400 });
        w.AddNpc(npc);

        w.Tick(1);
        // ScheduleSystem should skip (Distant)
        Assert.Equal(0, npc.Schedule.TaskStack.Count);
        // AiSystem should skip
        Assert.Null(npc.Ai.CurrentGoal);
    }

    [Fact]
    public void ActiveRegionNPC_ScheduleAndAIRun()
    {
        var w = new World();
        w.RegisterSystem(new NeedSystem());
        w.RegisterSystem(new ScheduleSystem());
        w.RegisterSystem(new AiSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New())) { Tier = SimulationTier.ActiveRegion };
        npc.Schedule.DailyRoutine.Add(new ScheduleBlock { Activity = ActivityType.Work, StartSecondOfDay = 0, EndSecondOfDay = 86400 });
        w.AddNpc(npc);

        w.Tick(1);
        // ScheduleSystem runs
        Assert.Equal(1, npc.Schedule.TaskStack.Count);
        Assert.Equal(ActivityType.Work, npc.Schedule.TaskStack.Peek());
        // AiSystem runs
        Assert.NotNull(npc.Ai.CurrentGoal);
    }

    [Fact]
    public void TierChange_FromActiveToDistant_ScheduleTaskPersists()
    {
        var w = new World();
        w.RegisterSystem(new ScheduleSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New())) { Tier = SimulationTier.ActiveRegion };
        npc.Schedule.DailyRoutine.Add(new ScheduleBlock { Activity = ActivityType.Work, StartSecondOfDay = 0, EndSecondOfDay = 86400 });
        w.AddNpc(npc);

        w.Tick(1); // pushes Work
        Assert.Equal(1, npc.Schedule.TaskStack.Count);

        // Change tier to Distant
        npc.Tier = SimulationTier.Distant;
        w.Tick(1); // ScheduleSystem skips, task stack unchanged
        Assert.Equal(1, npc.Schedule.TaskStack.Count);
        Assert.Equal(ActivityType.Work, npc.Schedule.TaskStack.Peek());

        // Change back to ActiveRegion
        npc.Tier = SimulationTier.ActiveRegion;
        w.Tick(1); // ScheduleSystem runs, desired is Work, stack has 1, no duplicate push
        Assert.Equal(1, npc.Schedule.TaskStack.Count);
    }
}
