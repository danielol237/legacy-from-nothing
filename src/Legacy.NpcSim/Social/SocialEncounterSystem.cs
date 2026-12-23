using System.Numerics;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.AI;

namespace Legacy.NpcSim.Social;

/// <summary>Coarse, engine-independent nearby-agent discovery using a retained spatial hash.</summary>
public sealed class SocialEncounterSystem : ISocialSystem
{
    private const float CellSize = 20f;
    private const float EncounterRadius = 15f;
    private const double RefreshSeconds = 5d;
    private readonly Dictionary<long, List<NpcRecord>> _cells = new();
    private double _elapsed;
    private bool _initialized;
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
            if (npc.Tier >= SimulationTier.Distant || !npc.SociallyAvailable || IsUnavailableActivity(npc.CurrentActivity)) continue;
            NpcRecord? nearest = null;
            float nearestDistanceSquared = radiusSquared;
            int cellX = Cell(npc.Position.X), cellY = Cell(npc.Position.Y);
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
                    if (distanceSquared > nearestDistanceSquared) continue;
                    if (MathF.Abs(distanceSquared - nearestDistanceSquared) < 0.0001f && nearest is not null
                        && string.CompareOrdinal(otherId, nearest.StableId) >= 0) continue;
                    nearest = other;
                    nearestDistanceSquared = distanceSquared;
                }
            }

            if (nearest is not null)
                npc.CurrentSocialOpportunity = new SocialDecisionContext("public_encounter", nearest.StableId, npc.LocationId);
        }
    }

    private static bool IsUnavailableActivity(string activity) =>
        string.Equals(activity, "sleeping", StringComparison.OrdinalIgnoreCase)
        || string.Equals(activity, "private", StringComparison.OrdinalIgnoreCase);

    private static int Cell(float coordinate) => (int)MathF.Floor(coordinate / CellSize);
    private static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;
}
