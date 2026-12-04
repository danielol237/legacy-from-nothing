using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.Needs;

/// <summary>Updates needs for all NPCs based on elapsed game time. Distant NPCs still progress.</summary>
public sealed class NeedSystem : IWorldSystem
{
    public int Order => 10;

    public void Update(World world, double realDeltaSeconds)
    {
        var gameDelta = WorldClock.RealToGameSeconds(realDeltaSeconds);
        foreach (var npc in world.Npcs)
        {
            // All tiers progress needs; fidelity differs elsewhere.
            npc.Needs.Update(gameDelta);
        }
    }
}
