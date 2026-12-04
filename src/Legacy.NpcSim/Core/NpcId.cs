using System;

namespace Legacy.NpcSim.Core;

/// <summary>Stable, unique identifier for an NPC. Survives save/load.</summary>
public readonly record struct NpcId(Guid Value)
{
    public bool IsValid => Value != Guid.Empty;

    public static NpcId New() => new(Guid.NewGuid());

    public static bool TryParse(string? text, out NpcId id)
    {
        if (Guid.TryParse(text, out var g) && g != Guid.Empty)
        {
            id = new NpcId(g);
            return true;
        }
        id = default;
        return false;
    }

    public override string ToString() => Value.ToString("D");
}
