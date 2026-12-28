namespace Legacy.NpcSim.Memory;

public enum EmotionType { Fear, Trust, Grief, Affection, Anger, Resentment }

/// <summary>A bounded, decaying affective residue attached to a subject, place or event.</summary>
public sealed class EmotionalTrace
{
    public string Id { get; }
    public EmotionType Emotion { get; }
    public string? SubjectId { get; }
    public string? LocationId { get; }
    public string? EventId { get; }
    public float Intensity { get; private set; }
    public float Valence { get; }
    public double CreatedAtSimHours { get; }
    public double LastTriggeredAtSimHours { get; private set; }
    public double HalfLifeHours { get; }
    public bool Protected { get; }
    public MemoryProvenance Provenance { get; }

    public EmotionalTrace(string id, EmotionType emotion, float intensity, float valence,
        double createdAtSimHours, double halfLifeHours = 168d, bool protectedFromCapacityEviction = false,
        string? subjectId = null, string? locationId = null, string? eventId = null,
        MemoryProvenance provenance = MemoryProvenance.Experienced, double? lastTriggeredAtSimHours = null)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Trace id is required.", nameof(id));
        if (!Enum.IsDefined(emotion)) throw new ArgumentOutOfRangeException(nameof(emotion));
        Unit(intensity, nameof(intensity));
        if (!float.IsFinite(valence) || valence < -1f || valence > 1f) throw new ArgumentOutOfRangeException(nameof(valence));
        Time(createdAtSimHours, nameof(createdAtSimHours));
        if (!double.IsFinite(halfLifeHours) || halfLifeHours <= 0d) throw new ArgumentOutOfRangeException(nameof(halfLifeHours));
        if (!Enum.IsDefined(provenance)) throw new ArgumentOutOfRangeException(nameof(provenance));
        if (lastTriggeredAtSimHours is { } triggered) Time(triggered, nameof(lastTriggeredAtSimHours));
        Id = id; Emotion = emotion; Intensity = intensity; Valence = valence;
        CreatedAtSimHours = createdAtSimHours; LastTriggeredAtSimHours = lastTriggeredAtSimHours ?? createdAtSimHours;
        HalfLifeHours = halfLifeHours; Protected = protectedFromCapacityEviction; Provenance = provenance;
        SubjectId = string.IsNullOrWhiteSpace(subjectId) ? null : subjectId;
        LocationId = string.IsNullOrWhiteSpace(locationId) ? null : locationId;
        EventId = string.IsNullOrWhiteSpace(eventId) ? null : eventId;
    }

    public float CurrentIntensity(double nowSimHours)
    {
        Time(nowSimHours, nameof(nowSimHours));
        return (float)(Intensity * Math.Pow(0.5d, (nowSimHours - LastTriggeredAtSimHours) / HalfLifeHours));
    }

    public void Retrigger(double nowSimHours, float boost)
    {
        Time(nowSimHours, nameof(nowSimHours)); Unit(boost, nameof(boost));
        float remaining = CurrentIntensity(nowSimHours);
        Intensity = Math.Clamp(MathF.Max(remaining, MathF.Min(1f, remaining + boost * (1f - remaining))), 0f, 1f);
        LastTriggeredAtSimHours = nowSimHours;
    }

    private static void Unit(float value, string name) { if (!float.IsFinite(value) || value < 0f || value > 1f) throw new ArgumentOutOfRangeException(name); }
    private static void Time(double value, string name) { if (!double.IsFinite(value) || value < 0d) throw new ArgumentOutOfRangeException(name); }
}
