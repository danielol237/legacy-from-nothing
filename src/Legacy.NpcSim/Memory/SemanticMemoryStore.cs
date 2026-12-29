namespace Legacy.NpcSim.Memory;

/// <summary>Bounded semantic beliefs. Evidence provenance is preserved and rumours cannot become experience.</summary>
public sealed class SemanticMemoryStore
{
    private readonly List<SemanticBelief> _beliefs = new();
    private readonly IReadOnlyList<SemanticBelief> _view;
    public int Capacity { get; }
    public long Revision { get; private set; }
    public IReadOnlyList<SemanticBelief> Beliefs => _view;

    public SemanticMemoryStore(int capacity = 100)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity; _view = _beliefs.AsReadOnly();
    }

    public SemanticBelief ObserveEvidence(string proposition, string? subjectId, string? context, float valence,
        bool supports, float confidence, MemoryProvenance provenance, string evidenceId, double nowSimHours,
        bool protectedFromCapacityEviction = false)
    {
        string id = CreateId(proposition, subjectId, context);
        var belief = _beliefs.FirstOrDefault(b => b.Id == id);
        if (belief is null)
        {
            belief = new SemanticBelief(id, proposition, subjectId, context, valence, 0f,
                provenance, nowSimHours, protectedFromCapacityEviction);
            _beliefs.Add(belief);
            belief.ApplyEvidence(supports, confidence, provenance, evidenceId, nowSimHours);
            Trim(nowSimHours);
        }
        else belief.ApplyEvidence(supports, confidence, provenance, evidenceId, nowSimHours);
        Revision++;
        return belief;
    }

    public float GetAppraisal(string? subjectId, string? locationId, string? situation, double nowSimHours)
    {
        float total = 0f;
        foreach (var belief in _beliefs)
        {
            bool match = (!string.IsNullOrWhiteSpace(subjectId) && belief.SubjectId == subjectId)
                || (!string.IsNullOrWhiteSpace(locationId) && belief.Context == locationId)
                || (!string.IsNullOrWhiteSpace(situation) && belief.Context == situation);
            if (!match) continue;
            belief.Decay(nowSimHours);
            total += belief.Appraisal;
        }
        return Math.Clamp(total, -1f, 1f);
    }

    public void Decay(double nowSimHours, float pruneBelow = 0.03f)
    {
        foreach (var belief in _beliefs) belief.Decay(nowSimHours);
        int before = _beliefs.Count;
        // Keep newly observed evidence available for explanation even when a
        // contradiction drives confidence to zero. It becomes eligible for
        // pruning on a later decay pass if it remains weak.
        _beliefs.RemoveAll(b => !b.Protected && b.Confidence < pruneBelow
            && b.LastUpdatedAtSimHours < nowSimHours);
        if (before != _beliefs.Count) Revision++;
    }

    public void Clear() { _beliefs.Clear(); Revision++; }
    public void Restore(SemanticBelief belief, double nowSimHours) { _beliefs.Add(belief); Trim(nowSimHours); Revision++; }

    private void Trim(double nowSimHours)
    {
        while (_beliefs.Count > Capacity)
        {
            var victim = _beliefs.Where(b => !b.Protected).OrderBy(b => b.Confidence).ThenBy(b => b.LastUpdatedAtSimHours).FirstOrDefault();
            if (victim is null) break;
            _beliefs.Remove(victim);
        }
    }
    private static float ProvenanceWeight(MemoryProvenance provenance) => provenance switch { MemoryProvenance.Experienced => 1f, MemoryProvenance.Inferred => .65f, MemoryProvenance.Told => .45f, _ => .25f };
    private static string CreateId(string proposition, string? subjectId, string? context) =>
        $"belief:{subjectId ?? "*"}:{context ?? "*"}:{proposition.Trim().ToLowerInvariant()}";
}
