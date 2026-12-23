using System.Numerics;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Memory;

namespace Legacy.NpcSim.Social;

/// <summary>Turns appraisals into world-state changes and closes the experience loop.</summary>
public sealed class SocialActionSystem : ISocialSystem
{
    private const float InteractionDistance = 2.5f;
    private const float ApproachStep = 1f;
    private long _nextEncounter;
    private readonly HashSet<NpcRecord> _processedThisTick = new();
    private readonly Dictionary<string, NpcRecord> _byId = new(StringComparer.Ordinal);
    public int Order => 40;

    public void Update(World world, double realDeltaSeconds)
    {
        _byId.Clear();
        foreach (var npc in world.Npcs) _byId[npc.StableId] = npc;
        _processedThisTick.Clear();
        double nowSimHours = world.Clock.GameTimeSeconds / 3600d;

        foreach (var npc in world.Npcs)
        {
            if (_processedThisTick.Contains(npc)) continue;
            if (npc.CurrentSocialOpportunity is not { } context || npc.Ai.LastSocialDecision is not { } decision
                || context.TargetId is null || !_byId.TryGetValue(context.TargetId, out var other))
            {
                npc.Ai.LastSocialAction = SocialActionKind.None;
                npc.Ai.LastSocialActionTargetId = null;
                continue;
            }

            npc.Ai.LastSocialActionTargetId = context.TargetId;
            switch (decision.Response)
            {
                case SocialResponse.Avoid:
                    MoveAway(npc, other);
                    SetAction(npc, SocialActionKind.MaintainDistance);
                    break;
                case SocialResponse.Observe:
                    SetAction(npc, SocialActionKind.ObserveNearby);
                    break;
                case SocialResponse.Engage:
                    if (Vector2.DistanceSquared(npc.Position, other.Position) > InteractionDistance * InteractionDistance)
                    {
                        MoveToward(npc, other);
                        SetAction(npc, SocialActionKind.Approach);
                    }
                    else if (other.Ai.LastSocialDecision?.Response == SocialResponse.Engage
                             && other.CurrentSocialOpportunity?.TargetId == npc.StableId
                             && CanInteract(npc, nowSimHours) && CanInteract(other, nowSimHours))
                    {
                        if (string.CompareOrdinal(npc.StableId, other.StableId) < 0)
                        {
                            CompleteEncounter(npc, other, nowSimHours);
                            _processedThisTick.Add(npc);
                            _processedThisTick.Add(other);
                        }
                        else
                            SetAction(npc, SocialActionKind.Interact);
                    }
                    else
                    {
                        SetAction(npc, other.Ai.LastSocialDecision?.Response == SocialResponse.Avoid
                            ? SocialActionKind.Decline : SocialActionKind.ObserveNearby);
                    }
                    break;
            }
        }
    }

    private void CompleteEncounter(NpcRecord first, NpcRecord second, double nowSimHours)
    {
        string encounterId = (++_nextEncounter).ToString(System.Globalization.CultureInfo.InvariantCulture);
        ApplyPerspective(first, second, nowSimHours, encounterId);
        ApplyPerspective(second, first, nowSimHours, encounterId);
        first.Ai.LastSocialActionTargetId = second.StableId;
        second.Ai.LastSocialActionTargetId = first.StableId;
        SetAction(first, SocialActionKind.Interact);
        SetAction(second, SocialActionKind.Interact);
        first.SociallyAvailable = true;
        second.SociallyAvailable = true;
        first.SocialInteractionReadyAtSimHours = nowSimHours + 1d;
        second.SocialInteractionReadyAtSimHours = nowSimHours + 1d;
    }

    private static void ApplyPerspective(NpcRecord self, NpcRecord other, double nowSimHours, string encounterId)
    {
        string otherId = other.StableId;
        var relationship = self.Relationships.GetOrCreate(otherId);
        float valence = Math.Clamp(
            0.60f * (other.Personality.Agreeableness - 0.5f) * 2f
          + 0.25f * (self.Personality.Agreeableness - 0.5f) * 2f
          + 0.15f * (relationship.Respect - 0.5f) * 2f,
            -1f, 1f);
        relationship.ApplyInteraction(valence, other);
        self.Memories.Add(new EpisodicMemory(
            $"encounter-{encounterId}-{self.StableId}",
            $"Social encounter with {otherId}",
            MemoryProvenance.Experienced,
            nowSimHours,
            MathF.Abs(valence),
            0.65f,
            repetitionCount: 1,
            consequenceMagnitude: MathF.Abs(valence),
            situationTag: "public_encounter",
            targetId: otherId,
            locationId: self.LocationId,
            valence: valence,
            confidence: 1f), nowSimHours);
    }

    private static bool CanInteract(NpcRecord npc, double nowSimHours) =>
        npc.SociallyAvailable && nowSimHours >= npc.SocialInteractionReadyAtSimHours;

    private static void MoveToward(NpcRecord npc, NpcRecord other)
    {
        Vector2 direction = other.Position - npc.Position;
        if (direction.LengthSquared() > 0f) npc.Position += Vector2.Normalize(direction) * ApproachStep;
    }

    private static void MoveAway(NpcRecord npc, NpcRecord other)
    {
        Vector2 direction = npc.Position - other.Position;
        if (direction.LengthSquared() > 0f) npc.Position += Vector2.Normalize(direction) * ApproachStep;
    }

    private static void SetAction(NpcRecord npc, SocialActionKind action)
    {
        npc.Ai.LastSocialAction = action;
        npc.Ai.SocialActionCount++;
    }
}
