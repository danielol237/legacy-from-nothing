using System;

namespace Legacy.NpcSim.Core;

/// <summary>Stable, unique identifier for an NPC. Survives save/load.</summary>
public readonly record struct NpcId(Guid Value)
{
    public static NpcId New() => new(Guid.NewGuid());

    public static bool TryParse(string? text, out NpcId id)
    {
        if (Guid.TryParse(text, out var g))
        {
            id = new NpcId(g);
            return true;
        }
        id = default;
        return false;
    }

    public override string ToString() => Value.ToString("D");
}
