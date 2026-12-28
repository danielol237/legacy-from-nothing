using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Memory;
using Legacy.NpcSim.Social;

namespace Legacy.NpcSim.AI;

public enum SocialResponse { Avoid, Observe, Engage }
public enum SocialActionKind { None, Approach, ObserveNearby, MaintainDistance, Interact, Decline }
public enum SocialContactState { None, Initiated, Accepted, Hesitated, Rejected, Ignored, Withdrawn }
public enum EpistemicStatus { KnownExperience, Belief, Suspected }

public sealed record SocialDecisionContext(string SituationTag, string? TargetId, string? LocationId);

public sealed record SocialDecision(
    SocialResponse Response,
    float Confidence,
    float EvidenceStrength,
    EpistemicStatus StrongestEvidenceStatus,
    IReadOnlyList<string> SupportingMemoryIds);

/// <summary>Appraises personally relevant memories before selecting a social response.</summary>
public static class MemoryAwareSocialDecision
{
    private const double ConfidenceHalfLifeHours = 504d;

    public static SocialDecision Decide(
        EpisodicMemoryStore memories,
        NpcPersonality personality,
        SocialDecisionContext context,
        double nowSimHours,
        RelationshipDimensions? relationship = null,
        EmotionalMemoryStore? emotionalMemories = null,
        SemanticMemoryStore? semanticMemories = null)
    {
        ArgumentNullException.ThrowIfNull(memories);
        ArgumentNullException.ThrowIfNull(personality);
        ArgumentNullException.ThrowIfNull(context);
        if (!double.IsFinite(nowSimHours) || nowSimHours < 0d) throw new ArgumentOutOfRangeException(nameof(nowSimHours));

        double weightedValence = 0d;
        double totalWeight = 0d;
        double negativeWeight = 0d;
        double weightedConfidence = 0d;
        var supporting = new List<(EpisodicMemory Memory, float Weight, EpistemicStatus Status)>();

        foreach (var memory in memories.Memories)
        {
            float match = Match(memory, context);
            if (match <= 0f) continue;

            double age = nowSimHours - memory.OccurredAtSimHours;
            if (age < 0d) throw new ArgumentOutOfRangeException(nameof(nowSimHours), "Current simulation time precedes a stored memory.");
            float provenanceWeight = ProvenanceWeight(memory.Provenance);
            float confidence = (float)(memory.Confidence * Math.Pow(0.5d, age / ConfidenceHalfLifeHours));
            float weight = match * provenanceWeight * confidence * MemorySalience.Calculate(memory, nowSimHours);
            if (weight <= 0.0001f) continue;

            totalWeight += weight;
            weightedValence += weight * memory.Valence;
            if (memory.Valence < 0f) negativeWeight += weight * -memory.Valence;
            weightedConfidence += weight * confidence;
            supporting.Add((memory, weight, StatusFor(memory)));
        }

        float evidenceStrength = (float)Math.Min(1d, totalWeight);
        float rememberedValence = totalWeight == 0d ? 0f : (float)(weightedValence / totalWeight);
        float rememberedRisk = totalWeight == 0d ? 0f : (float)Math.Min(1d, negativeWeight / totalWeight);
        float emotionalAppraisal = emotionalMemories?.GetAppraisal(context.TargetId, context.LocationId, null, nowSimHours) ?? 0f;
        float semanticAppraisal = semanticMemories?.GetAppraisal(context.TargetId, context.LocationId, context.SituationTag, nowSimHours) ?? 0f;

        // Personality supplies a starting disposition. Retrieved experience can outweigh it,
        // so a trait changes the default without fixing the NPC's response permanently.
        float baseline = (personality.Extraversion - 0.5f) * 0.20f
                       + (personality.Agreeableness - 0.5f) * 0.12f
                       + (personality.Openness - 0.5f) * 0.08f;
        if (relationship is not null)
            baseline += (relationship.Trust - 0.5f) * 0.10f
                      + relationship.Affection * 0.08f
                      + (relationship.Familiarity - 0.25f) * 0.04f
                      + (relationship.Respect - 0.5f) * 0.04f
                      + relationship.Admiration * 0.03f
                      + relationship.Dependence * 0.03f
                      - relationship.Resentment * 0.12f
                      - relationship.Rivalry * 0.04f;
        float appraisal = baseline + rememberedValence * evidenceStrength * 0.72f
                        + emotionalAppraisal * 0.35f
                        + semanticAppraisal * 0.25f
                        - personality.Neuroticism * rememberedRisk * evidenceStrength * 0.38f;

        SocialResponse response = appraisal <= -0.20f
            ? SocialResponse.Avoid
            : appraisal >= 0.12f
                ? SocialResponse.Engage
                : SocialResponse.Observe;

        var strongest = supporting.OrderByDescending(item => item.Weight).FirstOrDefault();
        float confidenceResult = supporting.Count == 0
            ? 0f
            : (float)Math.Clamp(weightedConfidence / totalWeight * evidenceStrength, 0d, 1d);
        return new SocialDecision(response, confidenceResult, evidenceStrength,
            supporting.Count == 0 ? EpistemicStatus.Suspected : strongest.Status,
            supporting.OrderByDescending(item => item.Weight).Select(item => item.Memory.Id).ToArray());
    }

    private static float Match(EpisodicMemory memory, SocialDecisionContext context)
    {
        bool sameTarget = !string.IsNullOrWhiteSpace(context.TargetId)
            && string.Equals(memory.TargetId, context.TargetId, StringComparison.Ordinal);
        bool sameLocation = !string.IsNullOrWhiteSpace(context.LocationId)
            && string.Equals(memory.LocationId, context.LocationId, StringComparison.Ordinal);
        bool sameSituation = !string.IsNullOrWhiteSpace(context.SituationTag)
            && string.Equals(memory.SituationTag, context.SituationTag, StringComparison.OrdinalIgnoreCase);

        if (!sameTarget && !sameLocation && !sameSituation) return 0f;
        float match = sameTarget ? 0.65f : 0f;
        if (sameLocation) match = MathF.Max(match, 0.55f);
        if (sameSituation) match = MathF.Max(match, 0.75f);
        if (sameTarget && sameSituation) match = MathF.Min(1f, match + 0.25f);
        return match;
    }

    private static float ProvenanceWeight(MemoryProvenance provenance) => provenance switch
    {
        MemoryProvenance.Experienced => 1f,
        MemoryProvenance.Inferred => 0.65f,
        MemoryProvenance.Told => 0.45f,
        MemoryProvenance.Misremembered => 0.25f,
        _ => 0f
    };

    private static EpistemicStatus StatusFor(EpisodicMemory memory) => memory.Provenance switch
    {
        MemoryProvenance.Experienced => EpistemicStatus.KnownExperience,
        MemoryProvenance.Inferred => EpistemicStatus.Belief,
        MemoryProvenance.Told when memory.Confidence >= 0.6f => EpistemicStatus.Belief,
        _ => EpistemicStatus.Suspected
    };
}
