namespace Legacy.NpcSim.Memory;

/// <summary>A revisable, explainable proposition. Confidence is support for this proposition, not objective truth.</summary>
public sealed class SemanticBelief
{
    private readonly List<string> _evidenceIds = new();
    public string Id { get; }
    public string Proposition { get; }
    public string? SubjectId { get; }
    public string? Context { get; }
    public float Valence { get; }
    public float Confidence { get; private set; }
    public MemoryProvenance Provenance { get; private set; }
    public int SupportingEvidenceCount { get; private set; }
    public int ContradictingEvidenceCount { get; private set; }
    public double CreatedAtSimHours { get; }
    public double LastUpdatedAtSimHours { get; private set; }
    public bool Protected { get; }
    public IReadOnlyList<string> EvidenceIds => _evidenceIds;
    public float Appraisal => Valence * Confidence * (SupportingEvidenceCount >= ContradictingEvidenceCount ? 1f : -1f);

    public SemanticBelief(string id, string proposition, string? subjectId, string? context, float valence,
        float confidence, MemoryProvenance provenance, double createdAtSimHours, bool protectedFromCapacityEviction = false,
        int supportingEvidenceCount = 0, int contradictingEvidenceCount = 0, IEnumerable<string>? evidenceIds = null,
        double? lastUpdatedAtSimHours = null)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(proposition)) throw new ArgumentException("Belief identity and proposition are required.");
        if (!float.IsFinite(valence) || valence < -1f || valence > 1f) throw new ArgumentOutOfRangeException(nameof(valence));
        Unit(confidence, nameof(confidence)); Time(createdAtSimHours, nameof(createdAtSimHours));
        if (!Enum.IsDefined(provenance)) throw new ArgumentOutOfRangeException(nameof(provenance));
        if (supportingEvidenceCount < 0 || contradictingEvidenceCount < 0) throw new ArgumentOutOfRangeException(nameof(supportingEvidenceCount));
        Id = id; Proposition = proposition.Trim(); SubjectId = string.IsNullOrWhiteSpace(subjectId) ? null : subjectId;
        Context = string.IsNullOrWhiteSpace(context) ? null : context; Valence = valence; Confidence = confidence;
        Provenance = provenance; CreatedAtSimHours = createdAtSimHours; LastUpdatedAtSimHours = lastUpdatedAtSimHours ?? createdAtSimHours;
        Protected = protectedFromCapacityEviction; SupportingEvidenceCount = supportingEvidenceCount; ContradictingEvidenceCount = contradictingEvidenceCount;
        if (evidenceIds is not null) foreach (var evidence in evidenceIds.Where(e => !string.IsNullOrWhiteSpace(e)).Take(8)) _evidenceIds.Add(evidence);
    }

    public void ApplyEvidence(bool supports, float evidenceConfidence, MemoryProvenance provenance, string evidenceId, double nowSimHours)
    {
        Unit(evidenceConfidence, nameof(evidenceConfidence)); Time(nowSimHours, nameof(nowSimHours));
        if (!Enum.IsDefined(provenance)) throw new ArgumentOutOfRangeException(nameof(provenance));
        float provenanceWeight = provenance switch { MemoryProvenance.Experienced => 1f, MemoryProvenance.Inferred => 0.65f, MemoryProvenance.Told => 0.45f, _ => 0.25f };
        float weight = evidenceConfidence * provenanceWeight;
        if (supports) { Confidence += (1f - Confidence) * 0.28f * weight; SupportingEvidenceCount++; }
        else { Confidence -= Confidence * 0.34f * weight; ContradictingEvidenceCount++; }
        Provenance = Stronger(Provenance, provenance);
        if (!string.IsNullOrWhiteSpace(evidenceId) && !_evidenceIds.Contains(evidenceId, StringComparer.Ordinal) && _evidenceIds.Count < 8) _evidenceIds.Add(evidenceId);
        LastUpdatedAtSimHours = nowSimHours;
    }

    public void Decay(double nowSimHours, double halfLifeHours = 720d)
    {
        Time(nowSimHours, nameof(nowSimHours));
        if (!double.IsFinite(halfLifeHours) || halfLifeHours <= 0d) throw new ArgumentOutOfRangeException(nameof(halfLifeHours));
        Confidence = (float)(Confidence * Math.Pow(0.5d, (nowSimHours - LastUpdatedAtSimHours) / halfLifeHours));
    }

    private static MemoryProvenance Stronger(MemoryProvenance a, MemoryProvenance b) => (MemoryProvenance)Math.Min((int)a, (int)b);
    private static void Unit(float value, string name) { if (!float.IsFinite(value) || value < 0f || value > 1f) throw new ArgumentOutOfRangeException(name); }
    private static void Time(double value, string name) { if (!double.IsFinite(value) || value < 0d) throw new ArgumentOutOfRangeException(name); }
}
