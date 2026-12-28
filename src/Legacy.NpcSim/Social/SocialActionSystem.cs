using System.Numerics;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Memory;

namespace Legacy.NpcSim.Social;

/// <summary>Executes a bounded visible social response after AI appraisal.</summary>
public sealed class SocialActionSystem : ISocialSystem
{
    private const float InteractionDistance = 2.5f;
    private const float MovementUnitsPerRealSecond = 1f;
    private const double MaxVisibleMovementSecondsPerUpdate = 0.8d;
    private readonly HashSet<NpcRecord> _processedThisTick = new();
    private readonly Dictionary<string, NpcRecord> _byId = new(StringComparer.Ordinal);
    public int Order => 40;

    public void Update(World world, double realDeltaSeconds)
    {
        if (world.IsOfflineAdvance) return;
        _byId.Clear();
        foreach (var npc in world.Npcs) _byId[npc.StableId] = npc;
        _processedThisTick.Clear();
        double movementSeconds = Math.Clamp(realDeltaSeconds, 0d, MaxVisibleMovementSecondsPerUpdate);
        float movementDistance = (float)(movementSeconds * MovementUnitsPerRealSecond);
        double nowSimHours = world.Clock.GameTimeSeconds / 3600d;

        foreach (var npc in world.Npcs)
        {
            if (_processedThisTick.Contains(npc)) continue;
            if (npc.CurrentSocialOpportunity is not { } context || npc.Ai.LastSocialDecision is not { } decision
                || context.TargetId is null || !_byId.TryGetValue(context.TargetId, out var other))
            {
                npc.Ai.LastSocialAction = SocialActionKind.None;
                npc.Ai.LastSocialActionTargetId = null;
                npc.Ai.LastSocialContactState = SocialContactState.None;
                continue;
            }

            npc.Ai.LastSocialActionTargetId = context.TargetId;
            if (!CanInitiate(npc, nowSimHours))
            {
                SetAction(npc, SocialActionKind.ObserveNearby);
                continue;
            }

            switch (decision.Response)
            {
                case SocialResponse.Avoid:
                    MoveAway(npc, other, movementDistance);
                    npc.Ai.LastSocialContactState = SocialContactState.Withdrawn;
                    SetAction(npc, SocialActionKind.MaintainDistance);
                    break;
                case SocialResponse.Observe:
                    npc.Ai.LastSocialContactState = SocialContactState.Ignored;
                    SetAction(npc, SocialActionKind.ObserveNearby);
                    break;
                case SocialResponse.Engage:
                    float distanceSquared = Vector2.DistanceSquared(npc.Position, other.Position);
                    if (distanceSquared > InteractionDistance * InteractionDistance)
                    {
                        MoveToward(npc, other, movementDistance);
                        npc.Ai.LastSocialContactState = SocialContactState.Initiated;
                        SetAction(npc, SocialActionKind.Approach);
                    }
                    else
                    {
                        OfferContact(npc, other, nowSimHours);
                        _processedThisTick.Add(npc);
                        _processedThisTick.Add(other);
                    }
                    break;
            }
        }
    }

    private void OfferContact(NpcRecord initiator, NpcRecord receiver, double nowSimHours)
    {
        var receiverContext = new SocialDecisionContext("public_encounter", initiator.StableId, receiver.LocationId);
        receiver.Relationships.TryGet(initiator.StableId, out var relationship);
        var response = MemoryAwareSocialDecision.Decide(receiver.Memories, receiver.Personality,
            receiverContext, nowSimHours, relationship).Response;
        var outcome = SocialOutcomeInterpreter.Interpret(initiator, receiver, response);
        string encounterId = nowSimHours.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
            + "-" + initiator.StableId + "-" + receiver.StableId;
        ApplyPerspective(initiator, receiver, outcome.InitiatorValence, outcome.InitiatorRespectSignal, 0f,
            nowSimHours, encounterId, "initiator", outcome.Kind);
        ApplyPerspective(receiver, initiator, outcome.ReceiverValence, outcome.ReceiverRespectSignal,
            outcome.ReceiverDependenceSignal, nowSimHours, encounterId, "receiver", outcome.Kind);

        initiator.Ai.LastSocialContactState = response switch
        {
            SocialResponse.Engage => SocialContactState.Accepted,
            SocialResponse.Observe => SocialContactState.Hesitated,
            _ => SocialContactState.Rejected
        };
        receiver.Ai.LastSocialContactState = initiator.Ai.LastSocialContactState;
        initiator.Ai.LastSocialIntent = outcome.Intent;
        receiver.Ai.LastSocialIntent = outcome.Intent;
        initiator.Ai.LastSocialOutcome = outcome.Kind;
        receiver.Ai.LastSocialOutcome = outcome.Kind;
        initiator.Ai.LastSocialAction = response == SocialResponse.Avoid ? SocialActionKind.Decline : SocialActionKind.Interact;
        receiver.Ai.LastSocialAction = response switch
        {
            SocialResponse.Engage => SocialActionKind.Interact,
            SocialResponse.Observe => SocialActionKind.ObserveNearby,
            _ => SocialActionKind.MaintainDistance
        };
        initiator.Ai.SocialActionCount++;
        receiver.Ai.SocialActionCount++;
        initiator.SocialInteractionReadyAtSimHours = nowSimHours + (response == SocialResponse.Observe ? 0.25d : 1d);
        receiver.SocialInteractionReadyAtSimHours = nowSimHours + (response == SocialResponse.Observe ? 0.25d : 1d);
    }

    private static void ApplyPerspective(NpcRecord self, NpcRecord other, float valence, float respectSignal,
        float dependenceSignal, double nowSimHours, string encounterId, string role, SocialOutcomeKind outcomeKind)
    {
        var relationship = self.Relationships.GetOrCreate(other.StableId);
        relationship.ApplyInteraction(valence, respectSignal, dependenceSignal, nowSimHours, other);
        var memory = new EpisodicMemory(
            $"encounter-{encounterId}-{role}-{self.StableId}",
            $"{role} {outcomeKind} social encounter with {other.StableId}",
            MemoryProvenance.Experienced,
            nowSimHours,
            MathF.Abs(valence),
            Math.Clamp(0.45f + self.Personality.Neuroticism * 0.2f, 0f, 1f),
            repetitionCount: 1,
            consequenceMagnitude: MathF.Abs(valence),
            situationTag: "public_encounter",
            targetId: other.StableId,
            locationId: self.LocationId,
            valence: valence,
            confidence: 1f);
        self.Memories.Add(memory, nowSimHours);
        // Social contact is an immediate lived experience; consolidation will revisit it
        // later for repeated evidence and bounded semantic generalization.
        var emotion = valence <= -0.45f ? (self.Personality.Neuroticism >= 0.55f ? EmotionType.Fear : EmotionType.Resentment)
            : valence >= 0.45f ? EmotionType.Trust : EmotionType.Grief;
        self.EmotionalMemories.AddOrUpdate(new EmotionalTrace($"emotion:{emotion}:{other.StableId}", emotion,
            MathF.Abs(valence), valence, nowSimHours, valence < 0f ? 336d : 1008d,
            subjectId: other.StableId, locationId: self.LocationId, eventId: memory.Id, provenance: MemoryProvenance.Experienced), nowSimHours);
        self.SemanticMemories.ObserveEvidence("is trustworthy", other.StableId,
            "public_encounter", 1f, valence >= 0f, 1f, MemoryProvenance.Experienced, memory.Id, nowSimHours);
        self.Habits.Observe("social-visit", self.LocationId, valence, nowSimHours);
    }

    private static bool CanInitiate(NpcRecord npc, double nowSimHours) =>
        npc.SociallyAvailable && nowSimHours >= npc.SocialInteractionReadyAtSimHours;

    private static void MoveToward(NpcRecord npc, NpcRecord other, float maxDistance)
    {
        Vector2 direction = other.Position - npc.Position;
        float length = direction.Length();
        if (length <= InteractionDistance || length <= 0f) return;
        float step = MathF.Min(maxDistance, length - InteractionDistance);
        npc.Position += direction / length * step;
    }

    private static void MoveAway(NpcRecord npc, NpcRecord other, float maxDistance)
    {
        Vector2 direction = npc.Position - other.Position;
        float length = direction.Length();
        if (length > 0f) npc.Position += direction / length * MathF.Min(maxDistance, 15f);
    }

    private static void SetAction(NpcRecord npc, SocialActionKind action)
    {
        npc.Ai.LastSocialAction = action;
        npc.Ai.SocialActionCount++;
    }
}
