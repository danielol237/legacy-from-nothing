using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.Memory;

/// <summary>Deterministic, bounded conversion of salient episodes into affect and revisable beliefs.</summary>
public sealed class MemoryConsolidationSystem : IWorldSystem
{
    private const int MaxEpisodesPerNpcPerUpdate = 16;
    private readonly Dictionary<string, long> _lastRevisions = new(StringComparer.Ordinal);
    public int Order => 25;

    public void Update(World world, double realDeltaSeconds)
    {
        double now = world.Clock.GameTimeSeconds / 3600d;
        foreach (var npc in world.Npcs)
        {
            if (npc.Tier >= SimulationTier.Distant) continue;
            if (_lastRevisions.TryGetValue(npc.StableId, out var revision) && revision == npc.Memories.Revision)
            {
                npc.EmotionalMemories.Decay(now); npc.SemanticMemories.Decay(now); continue;
            }
            foreach (var memory in npc.Memories.Recall(now, MaxEpisodesPerNpcPerUpdate))
            {
                if (MemorySalience.Calculate(memory, now) < 0.10f && memory.RepetitionCount < 2) continue;
                Consolidate(npc, memory, now);
            }
            npc.EmotionalMemories.Decay(now);
            npc.SemanticMemories.Decay(now);
            _lastRevisions[npc.StableId] = npc.Memories.Revision;
        }
    }

    private static void Consolidate(NpcRecord npc, EpisodicMemory memory, double now)
    {
        EmotionType emotion = memory.Valence switch
        {
            <= -0.45f when npc.Personality.Neuroticism >= 0.55f => EmotionType.Fear,
            <= -0.45f when memory.TargetId is not null => EmotionType.Resentment,
            <= -0.10f => EmotionType.Grief,
            >= 0.45f when memory.TargetId is not null => EmotionType.Trust,
            _ => EmotionType.Affection
        };
        float intensity = Math.Clamp(memory.EmotionalIntensity * (0.75f + npc.Personality.Neuroticism * 0.35f)
            + memory.ConsequenceMagnitude * 0.2f, 0f, 1f);
        string traceId = $"emotion:{emotion}:{memory.TargetId ?? memory.LocationId ?? memory.Id}";
        npc.EmotionalMemories.AddOrUpdate(new EmotionalTrace(traceId, emotion, intensity, memory.Valence,
            memory.OccurredAtSimHours, HalfLife(emotion), memory.Protected, memory.TargetId, memory.LocationId,
            memory.Id, memory.Provenance), now);

        if (memory.TargetId is not null)
        {
            const string proposition = "is trustworthy";
            npc.SemanticMemories.ObserveEvidence(proposition, memory.TargetId, memory.SituationTag, 1f,
                supports: memory.Valence >= 0f, memory.Confidence, memory.Provenance, memory.Id, now, memory.Protected);
        }
        else if (memory.LocationId is not null)
        {
            const string proposition = "is safe and beneficial";
            npc.SemanticMemories.ObserveEvidence(proposition, null, memory.LocationId, 1f,
                supports: memory.Valence >= 0f, memory.Confidence, memory.Provenance, memory.Id, now, memory.Protected);
        }
    }

    private static double HalfLife(EmotionType emotion) => emotion switch
    {
        EmotionType.Fear or EmotionType.Anger or EmotionType.Resentment => 336d,
        EmotionType.Grief => 720d,
        _ => 1008d
    };
}
