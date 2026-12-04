using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.AI;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class Stage2IntegrationTests
{
    [Fact]
    public void SystemsRegisteredAndRun()
    {
        var w = new World();
        w.RegisterSystem(new NeedSystem());
        w.RegisterSystem(new ScheduleSystem());
        w.RegisterSystem(new AiSystem());
        var npc = new NpcRecord(new Identity.NpcIdentity(NpcId.New()));
        w.AddNpc(npc);
        var before = npc.Needs.Get(NeedType.Hunger).Value;
        w.Tick(3600); // 1 real hour -> 24 game hours
        Assert.True(npc.Needs.Get(NeedType.Hunger).Value < before);
    }

    [Fact]
    public void DistantNpcsSkipAiButNeedsProgress()
    {
        var w = new World();
        w.RegisterSystem(new NeedSystem());
        w.RegisterSystem(new AiSystem());
        var npc = new NpcRecord(new Identity.NpcIdentity(NpcId.New())) { Tier = SimulationTier.Distant };
        w.AddNpc(npc);
        var before = npc.Needs.Get(NeedType.Hunger).Value;
        w.Tick(3600);
        Assert.True(npc.Needs.Get(NeedType.Hunger).Value < before);
        // Ai not run; CurrentGoal may remain null
        Assert.Null(npc.Ai.CurrentGoal);
    }
}
