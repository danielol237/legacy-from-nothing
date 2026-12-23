using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Memory;

namespace Legacy.NpcSim;

/// <summary>Aggregate NPC record for Stage 1. Future modules attach via interfaces.</summary>
public sealed class NpcRecord
{
    public Identity.NpcIdentity Identity { get; }
    public Identity.NpcAppearance Appearance { get; set; } = new();
    public Identity.NpcPersonality Personality { get; set; } = new();
    public Needs.NpcNeeds Needs { get; set; } = new();
    public Schedule.NpcSchedule Schedule { get; set; } = new();
    public AI.AiComponent Ai { get; set; } = new AI.AiComponent();
    public Memory.EpisodicMemoryStore Memories { get; } = new(64);
    public AI.SocialDecisionContext? CurrentSocialOpportunity { get; set; }
    public SimulationTier Tier { get; set; } = SimulationTier.Full;

    public NpcRecord(Identity.NpcIdentity identity)
    {
        Identity = identity ?? throw new ArgumentNullException(nameof(identity));
    }
}
