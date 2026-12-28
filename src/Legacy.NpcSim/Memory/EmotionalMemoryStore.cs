namespace Legacy.NpcSim.Memory;

/// <summary>Bounded emotional residues with simulation-time exponential decay and re-triggering.</summary>
public sealed class EmotionalMemoryStore
{
    private readonly List<EmotionalTrace> _traces = new();
    private readonly HashSet<string> _ids = new(StringComparer.Ordinal);
    private readonly IReadOnlyList<EmotionalTrace> _view;
    public int Capacity { get; }
    public long Revision { get; private set; }
    public IReadOnlyList<EmotionalTrace> Traces => _view;

    public EmotionalMemoryStore(int capacity = 100)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity; _view = _traces.AsReadOnly();
    }

    public bool AddOrUpdate(EmotionalTrace trace, double nowSimHours)
    {
        ArgumentNullException.ThrowIfNull(trace);
        if (_traces.FirstOrDefault(t => t.Id == trace.Id) is { } existing)
        {
            existing.Retrigger(nowSimHours, trace.Intensity);
            Revision++; return true;
        }
        _ids.Add(trace.Id); _traces.Add(trace);
        Evict(nowSimHours); Revision++; return _ids.Contains(trace.Id);
    }

    public float GetAppraisal(string? subjectId, string? locationId, string? eventId, double nowSimHours)
    {
        float total = 0f;
        foreach (var trace in _traces)
        {
            if (!Matches(trace, subjectId, locationId, eventId)) continue;
            total += trace.Valence * trace.CurrentIntensity(nowSimHours);
        }
        return Math.Clamp(total, -1f, 1f);
    }

    public int Retrigger(string? subjectId, string? locationId, string? eventId, double nowSimHours, float boost = 0.25f)
    {
        int count = 0;
        foreach (var trace in _traces)
            if (Matches(trace, subjectId, locationId, eventId)) { trace.Retrigger(nowSimHours, boost); count++; }
        if (count > 0) Revision++;
        return count;
    }

    public void Decay(double nowSimHours, float pruneBelow = 0.01f)
    {
        if (!float.IsFinite(pruneBelow) || pruneBelow < 0f || pruneBelow > 1f) throw new ArgumentOutOfRangeException(nameof(pruneBelow));
        int before = _traces.Count;
        _traces.RemoveAll(t => !t.Protected && t.CurrentIntensity(nowSimHours) < pruneBelow);
        _ids.RemoveWhere(id => !_traces.Any(t => t.Id == id));
        if (before != _traces.Count) Revision++;
    }

    public void Clear() { _traces.Clear(); _ids.Clear(); Revision++; }

    public void Restore(EmotionalTrace trace, double nowSimHours) { AddOrUpdate(trace, nowSimHours); }

    private void Evict(double nowSimHours)
    {
        while (_traces.Count > Capacity)
        {
            var victim = _traces.Where(t => !t.Protected).OrderBy(t => t.CurrentIntensity(nowSimHours)).ThenBy(t => t.CreatedAtSimHours).FirstOrDefault();
            if (victim is null) break;
            _traces.Remove(victim); _ids.Remove(victim.Id);
        }
    }

    private static bool Matches(EmotionalTrace trace, string? subjectId, string? locationId, string? eventId) =>
        (!string.IsNullOrWhiteSpace(subjectId) && trace.SubjectId == subjectId)
        || (!string.IsNullOrWhiteSpace(locationId) && trace.LocationId == locationId)
        || (!string.IsNullOrWhiteSpace(eventId) && trace.EventId == eventId);
}
