using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.CausalHistory;

/// <summary>Polymorphic reference to any world entity.</summary>
public readonly record struct EntityReference
{
    public EntityType Type { get; init; }
    public string Id { get; init; }

    public static EntityReference Npc(NpcId id) => new(EntityType.Npc, id.ToString());
    public static EntityReference Business(string id) => new(EntityType.Business, id);
    public static EntityReference Building(string id) => new(EntityType.Building, id);
    public static EntityReference Item(string id) => new(EntityType.Item, id);
    public static EntityReference Faction(string id) => new(EntityType.Faction, id);
    public static EntityReference Region(string id) => new(EntityType.Region, id);
    public static EntityReference Player => new(EntityType.Player, "player");

    public bool IsValid => !string.IsNullOrEmpty(Id);
}

public enum EntityType { Npc, Business, Building, Item, Faction, Region, Player, Abstract }
