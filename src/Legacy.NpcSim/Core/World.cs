using System;
using System.Collections.Generic;
using Legacy.NpcSim.CausalHistory;

namespace Legacy.NpcSim.Core;

public sealed class World
{
    private readonly List<SystemEntry> _systems = new();
    private readonly List<NpcRecord> _npcs = new();
    private readonly List<IWorldSystem> _pendingSystems = new();
    private bool _isTicking;
    private long _nextSequence;

    public WorldClock Clock { get; } = new();
    public bool IsOfflineAdvance { get; private set; }
    public IReadOnlyList<NpcRecord> Npcs => _npcs;

    /// <summary>Stage 3A Causal History System (optional).</summary>
    public CausalHistorySystem? CausalHistory { get; private set; }

    /// <summary>Test-only access to registered systems in execution order (internal).</summary>
    internal IReadOnlyList<IWorldSystem> SystemsForTest => _systems.Select(e => e.System).ToList();

    public void RegisterCausalHistory(CausalHistorySystem system)
    {
        if (system == null) throw new ArgumentNullException(nameof(system));
        if (CausalHistory != null)
            throw new InvalidOperationException("CausalHistory already registered");
        if (_isTicking)
            throw new InvalidOperationException("Cannot register CausalHistory during active tick");
        RegisterSystem(system);
        CausalHistory = system;
    }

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

    /// <summary>Atomically replace the roster during snapshot restoration.</summary>
    public void ReplaceNpcRoster(IEnumerable<NpcRecord> npcs)
    {
        ArgumentNullException.ThrowIfNull(npcs);
        if (_isTicking) throw new InvalidOperationException("Cannot replace the NPC roster during an active tick");
        var replacement = npcs.ToList();
        var ids = new HashSet<NpcId>();
        foreach (var npc in replacement)
        {
            if (npc is null || npc.Identity is null || !npc.Identity.Id.IsValid)
                throw new ArgumentException("Every NPC must have a valid identity.", nameof(npcs));
            if (!Enum.IsDefined(typeof(SimulationTier), npc.Tier))
                throw new ArgumentException("NPC has an invalid simulation tier.", nameof(npcs));
            if (!ids.Add(npc.Identity.Id)) throw new InvalidOperationException($"Duplicate NPC id {npc.Identity.Id}.");
        }
        _npcs.Clear();
        _npcs.AddRange(replacement);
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

    /// <summary>
    /// Advance the world clock by real elapsed time after an application pause. Systems receive
    /// the complete elapsed interval once, so time-based state can update without replaying frames.
    /// Systems that represent visible presentation should suppress movement during this call.
    /// </summary>
    public void AdvanceOffline(double elapsedRealSeconds)
    {
        if (_isTicking) throw new InvalidOperationException("Cannot begin offline advance during an active tick");
        IsOfflineAdvance = true;
        try { Tick(elapsedRealSeconds); }
        finally { IsOfflineAdvance = false; }
    }
}
