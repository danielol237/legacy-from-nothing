using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.Schedule;

public interface IScheduleStore
{
    NpcSchedule GetSchedule(NpcId npcId);
}
