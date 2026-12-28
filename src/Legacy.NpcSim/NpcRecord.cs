using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Memory;
using Legacy.NpcSim.Social;
using System.Numerics;

namespace Legacy.NpcSim;

/// <summary>Aggregate NPC record for Stage 1. Future modules attach via interfaces.</summary>
public sealed class NpcRecord
{
    public Identity.NpcIdentity Identity { get; }
    public string StableId { get; }
    public Identity.NpcAppearance Appearance { get; set; } = new();
    public Identity.NpcPersonality Personality { get; set; } = new();
    public Needs.NpcNeeds Needs { get; set; } = new();
    public Schedule.NpcSchedule Schedule { get; set; } = new();
    public AI.AiComponent Ai { get; set; } = new AI.AiComponent();
    public Memory.EpisodicMemoryStore Memories { get; } = new(64);
    public Memory.EmotionalMemoryStore EmotionalMemories { get; } = new(100);
    public Memory.SemanticMemoryStore SemanticMemories { get; } = new(100);
    public AI.SocialDecisionContext? CurrentSocialOpportunity { get; set; }
    public List<AI.SocialDecisionContext> SocialOpportunities { get; } = new();
    public Vector2 Position { get; set; }
    public string LocationId { get; set; } = "public-space";
    public string CurrentActivity { get; set; } = "idle";
    public bool SociallyAvailable { get; set; } = true;
    public double SocialInteractionReadyAtSimHours { get; set; }
    public SocialRelationshipStore Relationships { get; } = new();
    public Habits.HabitStore Habits { get; } = new();
    public SimulationTier Tier { get; set; } = SimulationTier.Full;

    public NpcRecord(Identity.NpcIdentity identity)
    {
        Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        StableId = Identity.Id.ToString();
    }
}
