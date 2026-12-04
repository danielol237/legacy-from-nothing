namespace Legacy.NpcSim.Core;

/// <summary>Simulation level-of-detail tier for an NPC (see docs/decisions.md).</summary>
public enum SimulationTier
{
    Full = 0,
    ActiveRegion = 1,
    Distant = 2,
    Dormant = 3
}
