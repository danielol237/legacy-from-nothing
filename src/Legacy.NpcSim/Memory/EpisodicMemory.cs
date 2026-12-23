namespace Legacy.NpcSim.Memory;

public enum MemoryProvenance
{
    Experienced,
    Told,
    Inferred,
    Misremembered
}

/// <summary>A compact, engine-independent record of one remembered experience.</summary>
public sealed class EpisodicMemory
{
    public string Id { get; }
    public string Summary { get; }
    public MemoryProvenance Provenance { get; }
    public double OccurredAtSimHours { get; }
    public float EmotionalIntensity { get; }
    public float PersonalRelevance { get; }
    public int RepetitionCount { get; }
    public float ConsequenceMagnitude { get; }
    public bool Protected { get; }
    public string SituationTag { get; }
    public string? TargetId { get; }
    public string? LocationId { get; }
    public float Valence { get; }
    public float Confidence { get; }

    public EpisodicMemory(
        string id,
        string summary,
        MemoryProvenance provenance,
        double occurredAtSimHours,
        float emotionalIntensity,
        float personalRelevance,
        int repetitionCount = 1,
        float consequenceMagnitude = 0f,
        bool protectedFromCapacityEviction = false,
        string situationTag = "",
        string? targetId = null,
        string? locationId = null,
        float valence = 0f,
        float confidence = 1f)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Memory id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(summary)) throw new ArgumentException("Memory summary is required.", nameof(summary));
        if (!double.IsFinite(occurredAtSimHours) || occurredAtSimHours < 0d) throw new ArgumentOutOfRangeException(nameof(occurredAtSimHours));
        ValidateUnit(emotionalIntensity, nameof(emotionalIntensity));
        ValidateUnit(personalRelevance, nameof(personalRelevance));
        ValidateUnit(consequenceMagnitude, nameof(consequenceMagnitude));
        ValidateUnit(confidence, nameof(confidence));
        if (!float.IsFinite(valence) || valence < -1f || valence > 1f)
            throw new ArgumentOutOfRangeException(nameof(valence), "Valence must be finite and within [-1, 1].");
        if (repetitionCount < 1) throw new ArgumentOutOfRangeException(nameof(repetitionCount));
        if (!Enum.IsDefined(provenance)) throw new ArgumentOutOfRangeException(nameof(provenance));

        Id = id;
        Summary = summary;
        Provenance = provenance;
        OccurredAtSimHours = occurredAtSimHours;
        EmotionalIntensity = emotionalIntensity;
        PersonalRelevance = personalRelevance;
        RepetitionCount = repetitionCount;
        ConsequenceMagnitude = consequenceMagnitude;
        Protected = protectedFromCapacityEviction;
        SituationTag = situationTag?.Trim() ?? string.Empty;
        TargetId = string.IsNullOrWhiteSpace(targetId) ? null : targetId;
        LocationId = string.IsNullOrWhiteSpace(locationId) ? null : locationId;
        Valence = valence;
        Confidence = confidence;
    }

    private static void ValidateUnit(float value, string parameterName)
    {
        if (!float.IsFinite(value) || value < 0f || value > 1f)
            throw new ArgumentOutOfRangeException(parameterName, "Value must be finite and within [0, 1].");
    }
}
