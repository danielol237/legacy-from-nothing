using System;

namespace Legacy.NpcSim.CausalHistory;

/// <summary>Unique, immutable identifier for a historical event.
/// Globally unique deterministic identity: WorldId + monotonic sequence.
/// Survives save/load and deterministic replay.
/// </summary>
public readonly record struct EventId
{
    public Guid WorldId { get; init; }
    public long Sequence { get; init; }

    public static EventId Create(Guid worldId, long sequence) => new() { WorldId = worldId, Sequence = sequence };
    public static EventId Empty => new() { WorldId = Guid.Empty, Sequence = -1 };

    public bool IsValid => WorldId != Guid.Empty && Sequence >= 0;

    public override string ToString() => $"{WorldId}:{Sequence}";

    public int CompareTo(EventId other)
    {
        if (WorldId != other.WorldId)
            return WorldId.CompareTo(other.WorldId);
        return Sequence.CompareTo(other.Sequence);
    }
}
