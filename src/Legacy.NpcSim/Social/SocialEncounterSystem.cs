using System.Numerics;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Needs;

namespace Legacy.NpcSim.Social;

/// <summary>Coarse, engine-independent nearby-agent discovery using a retained spatial hash.</summary>
public sealed class SocialEncounterSystem : ISocialSystem
{
    private const float CellSize = 20f;
    private const float EncounterRadius = 15f;
    private const double RefreshSeconds = 5d;
    private readonly Dictionary<long, List<NpcRecord>> _cells = new();
    private readonly List<long> _emptyCells = new();
    private readonly List<(NpcRecord Npc, SocialResponse Response, bool Known, float Preference)> _candidates = new(16);
    private double _elapsed;
    private bool _initialized;
    public int RetainedCellCount => _cells.Count;
    public int Order => 20;

    public void Update(World world, double realDeltaSeconds)
    {
        _elapsed += realDeltaSeconds;
        if (_initialized && _elapsed < RefreshSeconds) return;
        _elapsed = 0d;
        _initialized = true;
        foreach (var cell in _cells.Values) cell.Clear();

        foreach (var npc in world.Npcs)
        {
            if (npc.Tier >= SimulationTier.Distant || !npc.SociallyAvailable || IsUnavailableActivity(npc.CurrentActivity)) continue;
            var key = Key(Cell(npc.Position.X), Cell(npc.Position.Y));
            if (!_cells.TryGetValue(key, out var occupants)) _cells.Add(key, occupants = new List<NpcRecord>(4));
            occupants.Add(npc);
        }

        float radiusSquared = EncounterRadius * EncounterRadius;
        foreach (var npc in world.Npcs)
        {
            npc.CurrentSocialOpportunity = null;
            npc.SocialOpportunities.Clear();
            if (npc.Tier >= SimulationTier.Distant || !npc.SociallyAvailable || IsUnavailableActivity(npc.CurrentActivity)) continue;
            int cellX = Cell(npc.Position.X), cellY = Cell(npc.Position.Y);
            _candidates.Clear();
            double nowHours = world.Clock.GameTimeSeconds / 3600d;
            for (int x = cellX - 1; x <= cellX + 1; x++)
            for (int y = cellY - 1; y <= cellY + 1; y++)
            {
                if (!_cells.TryGetValue(Key(x, y), out var occupants)) continue;
                foreach (var other in occupants)
                {
                    if (ReferenceEquals(npc, other)) continue;
                    if (!string.IsNullOrEmpty(npc.LocationId) && !string.IsNullOrEmpty(other.LocationId)
                        && !string.Equals(npc.LocationId, other.LocationId, StringComparison.Ordinal)) continue;
                    float distanceSquared = Vector2.DistanceSquared(npc.Position, other.Position);
                    string otherId = other.StableId;
                    if (distanceSquared > radiusSquared) continue;
                    npc.Relationships.TryGet(otherId, out var relationship);
                    var context = new SocialDecisionContext("public_encounter", otherId, npc.LocationId);
                    var response = AI.MemoryAwareSocialDecision.Decide(npc.Memories, npc.Personality, context,
                        nowHours, relationship, npc.EmotionalMemories, npc.SemanticMemories).Response;
                    float familiarity = relationship?.Familiarity ?? 0f;
                    float habit = npc.Habits.GetStrength("social-visit", other.LocationId, nowHours);
                    float preference = familiarity * 0.55f + habit * 0.15f
                        + (1f - distanceSquared / radiusSquared) * 0.30f;
                    bool known = familiarity >= 0.15f || HasTargetMemory(npc, otherId);
                    _candidates.Add((other, response, known, preference));
                }
            }

            if (_candidates.Count == 0) { npc.CurrentSocialOpportunity = null; continue; }

            // Introverted, socially satisfied agents can choose solitude even with people nearby.
            if (npc.Personality.Extraversion < 0.35f && npc.Needs.Get(NeedType.Social).Value > 0.65f)
            { npc.CurrentSocialOpportunity = null; continue; }

            _candidates.Sort((a, b) =>
            {
                if (a.Known != b.Known) return a.Known ? -1 : 1;
                // Avoid evidence is a strong disincentive, while personal history and bond familiarity
                // can outweigh a modest distance advantage. Remaining ties are stable by identity.
                int responseCompare = ResponsePreference(b.Response).CompareTo(ResponsePreference(a.Response));
                if (responseCompare != 0) return responseCompare;
                int preferenceCompare = b.Preference.CompareTo(a.Preference);
                return preferenceCompare != 0 ? preferenceCompare : string.CompareOrdinal(a.Npc.StableId, b.Npc.StableId);
            });

            foreach (var candidate in _candidates.Take(8))
                npc.SocialOpportunities.Add(new SocialDecisionContext("public_encounter", candidate.Npc.StableId, npc.LocationId));
            npc.CurrentSocialOpportunity = npc.SocialOpportunities[0];
        }

        // Keep capacity proportional to the currently occupied area rather than every cell ever visited.
        _emptyCells.Clear();
        foreach (var cell in _cells) if (cell.Value.Count == 0) _emptyCells.Add(cell.Key);
        foreach (var key in _emptyCells) _cells.Remove(key);
    }

    private static bool IsUnavailableActivity(string activity) =>
        string.Equals(activity, "sleeping", StringComparison.OrdinalIgnoreCase)
        || string.Equals(activity, "private", StringComparison.OrdinalIgnoreCase);

    private static int Cell(float coordinate) => (int)MathF.Floor(coordinate / CellSize);
    private static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;
    private static int ResponsePreference(SocialResponse response) => response switch
    {
        SocialResponse.Engage => 2,
        SocialResponse.Observe => 1,
        _ => 0
    };

    private static bool HasTargetMemory(NpcRecord npc, string targetId) =>
        npc.Memories.Memories.Any(memory => string.Equals(memory.TargetId, targetId, StringComparison.Ordinal));
}
