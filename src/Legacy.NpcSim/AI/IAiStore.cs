using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.AI;

public interface IAiStore
{
    AiComponent GetAi(NpcId npcId);
}
