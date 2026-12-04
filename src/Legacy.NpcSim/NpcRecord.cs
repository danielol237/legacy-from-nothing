using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;

namespace Legacy.NpcSim;

/// <summary>Aggregate NPC record for Stage 1. Future modules attach via interfaces.</summary>
public sealed class NpcRecord
{
    public Identity.NpcIdentity Identity { get; }
    public Identity.NpcAppearance Appearance { get; set; } = new();
    public Identity.NpcPersonality Personality { get; set; } = new();
    public SimulationTier Tier { get; set; } = SimulationTier.Full;

    public NpcRecord(Identity.NpcIdentity identity)
    {
        Identity = identity ?? throw new ArgumentNullException(nameof(identity));
    }
}
