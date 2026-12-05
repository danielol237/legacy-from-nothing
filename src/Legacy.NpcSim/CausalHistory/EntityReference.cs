using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.CausalHistory;

/// <summary>Polymorphic reference to any world entity.</summary>
public readonly record struct EntityReference
{
    public EntityType Type { get; init; }
    public string Id { get; init; }

    public static EntityReference Npc(NpcId id) => new() { Type = EntityType.Npc, Id = id.ToString() };
    public static EntityReference Business(string id) => new() { Type = EntityType.Business, Id = id };
    public static EntityReference Building(string id) => new() { Type = EntityType.Building, Id = id };
    public static EntityReference Item(string id) => new() { Type = EntityType.Item, Id = id };
    public static EntityReference Faction(string id) => new() { Type = EntityType.Faction, Id = id };
    public static EntityReference Region(string id) => new() { Type = EntityType.Region, Id = id };
    public static EntityReference Player => new() { Type = EntityType.Player, Id = "player" };

    public bool IsValid => !string.IsNullOrEmpty(Id);
}

public enum EntityType { Npc, Business, Building, Item, Faction, Region, Player, Abstract }
