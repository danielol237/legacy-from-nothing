using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.Core;

public sealed class World
{
    private readonly List<IWorldSystem> _systems = new();
    private readonly List<NpcRecord> _npcs = new();
    private readonly List<IWorldSystem> _pendingSystems = new();
    private bool _isTicking;
    private long _registrationSequence;

    public WorldClock Clock { get; } = new();
    public IReadOnlyList<NpcRecord> Npcs => _npcs;

    public void RegisterSystem(IWorldSystem system)
    {
        if (system is null) throw new ArgumentNullException(nameof(system));
        if (_isTicking)
        {
            _pendingSystems.Add(system);
            return;
        }
        _systems.Add(system);
        SortSystems();
    }

    public void UnregisterSystem(IWorldSystem system)
    {
        if (system is null) throw new ArgumentNullException(nameof(system));
        if (_isTicking)
        {
            _pendingSystems.Remove(system);
            // mark for removal after tick
            _systems.Remove(system);
            return;
        }
        _systems.Remove(system);
    }

    private void SortSystems()
    {
        _systems.Sort((a, b) =>
        {
            var c = a.Order.CompareTo(b.Order);
            if (c != 0) return c;
            // stable tie-breaker by registration order is not stored on interface;
            // fall back to stable list order by keeping insertion order via stable sort.
            return 0;
        });
    }

    public void AddNpc(NpcRecord npc)
    {
        if (npc is null) throw new ArgumentNullException(nameof(npc));
        if (npc.Identity is null) throw new ArgumentException("NPC identity required.", nameof(npc));
        if (!npc.Identity.Id.IsValid) throw new ArgumentException("NPC id invalid.", nameof(npc));
        if (!Enum.IsDefined(typeof(SimulationTier), npc.Tier))
            throw new ArgumentException("Invalid simulation tier.", nameof(npc));
        if (_npcs.Exists(n => n.Identity.Id == npc.Identity.Id))
            throw new InvalidOperationException($"Duplicate NPC id {npc.Identity.Id}.");
        _npcs.Add(npc);
    }

    public void Tick(double realDeltaSeconds)
    {
        _isTicking = true;
        try
        {
            Clock.Advance(realDeltaSeconds);
            // snapshot for deterministic iteration
            var snapshot = _systems.ToArray();
            foreach (var system in snapshot)
            {
                system.Update(this, realDeltaSeconds);
            }
        }
        finally
        {
            _isTicking = false;
            if (_pendingSystems.Count > 0)
            {
                _systems.AddRange(_pendingSystems);
                _pendingSystems.Clear();
                SortSystems();
            }
        }
    }
}
```

Wait stable tie-breaker: Need store registration sequence. Since IWorldSystem doesn't have sequence, we can wrap in a small class SystemEntry. Let's implement with wrapper to preserve registration order for equal Order. Simpler: maintain `_systems` as List and use stable sort? .NET List.Sort not stable. Use LINQ OrderBy (stable) with Order then original index. But original index changes. Better store entries with Sequence. Let's rewrite using a private struct.<|end|><|start|> assistant to=write_file<|channel|>analysis <|constrain|>xml<|message|><rfl:parameter name="content">
using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.Core;

public sealed class World
{
    private readonly List<SystemEntry> _systems = new();
    private readonly List<NpcRecord> _npcs = new();
    private readonly List<IWorldSystem> _pendingSystems = new();
    private bool _isTicking;
    private long _nextSequence;

    public WorldClock Clock { get; } = new();
    public IReadOnlyList<NpcRecord> Npcs => _npcs;

    private sealed class SystemEntry
    {
        public IWorldSystem System = default!;
        public long Sequence;
    }

    public void RegisterSystem(IWorldSystem system)
    {
        if (system is null) throw new ArgumentNullException(nameof(system));
        if (_isTicking)
        {
            _pendingSystems.Add(system);
            return;
        }
        _systems.Add(new SystemEntry { System = system, Sequence = _nextSequence++ });
        SortSystems();
    }

    public void UnregisterSystem(IWorldSystem system)
    {
        if (system is null) throw new ArgumentNullException(nameof(system));
        if (_isTicking)
        {
            _pendingSystems.Remove(system);
            _systems.RemoveAll(e => e.System == system);
            return;
        }
        _systems.RemoveAll(e => e.System == system);
    }

    private void SortSystems()
    {
        // stable: Order then registration sequence
        _systems.Sort((a, b) =>
        {
            var c = a.System.Order.CompareTo(b.System.Order);
            return c != 0 ? c : a.Sequence.CompareTo(b.Sequence);
        });
    }

    public void AddNpc(NpcRecord npc)
    {
        if (npc is null) throw new ArgumentNullException(nameof(npc));
        if (npc.Identity is null) throw new ArgumentException("NPC identity required.", nameof(npc));
        if (!npc.Identity.Id.IsValid) throw new ArgumentException("NPC id invalid.", nameof(npc));
        if (!Enum.IsDefined(typeof(SimulationTier), npc.Tier))
            throw new ArgumentException("Invalid simulation tier.", nameof(npc));
        if (_npcs.Exists(n => n.Identity.Id == npc.Identity.Id))
            throw new InvalidOperationException($"Duplicate NPC id {npc.Identity.Id}.");
        _npcs.Add(npc);
    }

    public void Tick(double realDeltaSeconds)
    {
        _isTicking = true;
        try
        {
            Clock.Advance(realDeltaSeconds);
            var snapshot = new IWorldSystem[_systems.Count];
            for (int i = 0; i < _systems.Count; i++) snapshot[i] = _systems[i].System;
            foreach (var system in snapshot)
            {
                system.Update(this, realDeltaSeconds);
            }
        }
        finally
        {
            _isTicking = false;
            if (_pendingSystems.Count > 0)
            {
                foreach (var s in _pendingSystems)
                    _systems.Add(new SystemEntry { System = s, Sequence = _nextSequence++ });
                _pendingSystems.Clear();
                SortSystems();
            }
        }
    }
}
