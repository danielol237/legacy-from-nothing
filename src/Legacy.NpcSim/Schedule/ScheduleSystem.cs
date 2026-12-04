using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.Schedule;

public sealed class ScheduleSystem : IWorldSystem
{
    public int Order => 20;

    public void Update(World world, double realDeltaSeconds)
    {
        var gameSeconds = WorldClock.RealToGameSeconds(realDeltaSeconds);
        var secondOfDay = (int)(world.Clock.GameTimeSeconds % 86400.0);
        foreach (var npc in world.Npcs)
        {
            if (npc.Tier >= SimulationTier.Distant) continue; // only active regions
            var desired = npc.Schedule.DesiredActivity(secondOfDay);
            if (npc.Schedule.TaskStack.Count == 0)
            {
                npc.Schedule.PushTask(desired);
            }
        }
    }
}
