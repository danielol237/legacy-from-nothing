using System;
using System.Collections.Generic;
using System.Linq;

namespace Legacy.NpcSim.Core;

/// <summary>
/// Root simulation container. Holds roster, systems pipeline, clock and event queue.
/// Engine-agnostic; no Unity types.
/// </summary>
public sealed class World
{
    private readonly List<IWorldSystem> _systems = new();
    private readonly List<NpcRecord> _npcs = new();

    public WorldClock Clock { get; } = new();

    public IReadOnlyList<NpcRecord> Npcs => _npcs;

    public void RegisterSystem(IWorldSystem system)
    {
        if (system is null) throw new ArgumentNullException(nameof(system));
        _systems.Add(system);
        _systems.Sort((a, b) => a.Order.CompareTo(b.Order));
    }

    public void AddNpc(NpcRecord npc)
    {
        if (npc is null) throw new ArgumentNullException(nameof(npc));
        if (_npcs.Exists(n => n.Identity.Id == npc.Identity.Id))
            throw new InvalidOperationException($"Duplicate NPC id {npc.Identity.Id}.");
        _npcs.Add(npc);
    }

    /// <summary>Deterministic, single-threaded tick.</summary>
    public void Tick(double realDeltaSeconds)
    {
        Clock.Advance(realDeltaSeconds);
        foreach (var system in _systems)
        {
            system.Update(this, realDeltaSeconds);
        }
    }
}
