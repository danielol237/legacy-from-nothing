using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.Needs;

public interface INeedsStore
{
    NpcNeeds GetNeeds(NpcId npcId);
}
