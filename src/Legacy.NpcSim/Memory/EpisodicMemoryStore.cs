namespace Legacy.NpcSim.Memory;

/// <summary>
/// Per-NPC hot episodic memory with a soft capacity. Protected memories are retained
/// when the cap is reached, so the store may temporarily exceed its configured size.
/// </summary>
public sealed class EpisodicMemoryStore
{
    private readonly List<EpisodicMemory> _memories = new();
    private readonly HashSet<string> _ids = new(StringComparer.Ordinal);
    private readonly IReadOnlyList<EpisodicMemory> _memoryView;

    public int Capacity { get; }
    public long Revision { get; private set; }
    public IReadOnlyList<EpisodicMemory> Memories => _memoryView;

    public EpisodicMemoryStore(int capacity)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
        _memoryView = _memories.AsReadOnly();
    }

    public void Clear()
    {
        _memories.Clear();
        _ids.Clear();
        Revision++;
    }

    public bool Add(EpisodicMemory memory, double nowSimHours)
    {
        ArgumentNullException.ThrowIfNull(memory);
        _ = MemorySalience.Calculate(memory, nowSimHours);
        if (!_ids.Add(memory.Id)) throw new InvalidOperationException($"Memory '{memory.Id}' already exists.");

        _memories.Add(memory);
        if (_memories.Count <= Capacity)
        {
            Revision++;
            return true;
        }

        var victim = _memories
            .Where(item => !item.Protected)
            .OrderBy(item => MemorySalience.Calculate(item, nowSimHours))
            .ThenBy(item => item.OccurredAtSimHours)
            .FirstOrDefault();

        if (victim is null)
        {
            Revision++;
            return true;
        }
        _memories.Remove(victim);
        _ids.Remove(victim.Id);
        bool retained = !ReferenceEquals(victim, memory);
        if (retained) Revision++;
        return retained;
    }

    public IReadOnlyList<EpisodicMemory> Recall(double nowSimHours, int limit)
    {
        if (limit < 0) throw new ArgumentOutOfRangeException(nameof(limit));
        foreach (var memory in _memories) _ = MemorySalience.Calculate(memory, nowSimHours);
        return _memories
            .OrderByDescending(memory => MemorySalience.Calculate(memory, nowSimHours))
            .ThenByDescending(memory => memory.OccurredAtSimHours)
            .Take(limit)
            .ToArray();
    }
}
