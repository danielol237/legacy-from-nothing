namespace Legacy.NpcSim.Core;

/// <summary>
/// Root simulation container. Holds the NPC roster, component stores, clock and event bus.
/// Engine-agnostic; no Unity types.
/// </summary>
public sealed class World
{
    public WorldClock Clock { get; } = new();
    // Component stores and roster will be added per module.
}
