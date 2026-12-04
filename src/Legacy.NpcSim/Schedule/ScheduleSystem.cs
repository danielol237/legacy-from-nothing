using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.Schedule;

public sealed class ScheduleSystem : IWorldSystem
{
    public int Order => 20;

    public void Update(World world, double realDeltaSeconds)
    {
        var secondOfDay = (int)(world.Clock.GameTimeSeconds % 86400.0);
        foreach (var npc in world.Npcs)
        {
            if (npc.Tier >= SimulationTier.Distant) continue; // only active regions
            var desired = npc.Schedule.DesiredActivity(secondOfDay);

            // Only push if task stack is empty or desired activity changed
            if (npc.Schedule.TaskStack.Count == 0)
            {
                npc.Schedule.PushTask(desired);
            }
            else
            {
                var current = npc.Schedule.TaskStack.Peek();
                // If the base task (bottom of stack) is schedule-driven and differs from desired, replace it
                // We need to check if the bottom task is an interruption or the base schedule task
                // For simplicity: if stack has only 1 item (the base schedule task) and it differs, update
                if (npc.Schedule.TaskStack.Count == 1 && current != desired)
                {
                    npc.Schedule.TaskStack.Pop();
                    npc.Schedule.PushTask(desired);
                }
            }
        }
    }
}
