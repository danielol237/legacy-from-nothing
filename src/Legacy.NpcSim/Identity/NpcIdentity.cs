using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.Identity;

/// <summary>Persistent identity of an NPC. Unique and stable across save/load.</summary>
public sealed class NpcIdentity
{
    public Core.NpcId Id { get; }
    public string GivenName { get; set; } = string.Empty;
    public string FamilyName { get; set; } = string.Empty;
    public string Species { get; set; } = "Human";

    public NpcIdentity(Core.NpcId id)
    {
        if (!id.IsValid) throw new ArgumentException("NPC id must be valid.", nameof(id));
        Id = id;
    }
}
