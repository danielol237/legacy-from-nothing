namespace Legacy.NpcSim.Memory;

/// <summary>Deterministic salience used for recall ordering and soft-cap eviction.</summary>
public static class MemorySalience
{
    public const double DefaultRecencyHalfLifeHours = 168d;

    public static float Calculate(EpisodicMemory memory, double nowSimHours, double recencyHalfLifeHours = DefaultRecencyHalfLifeHours)
    {
        ArgumentNullException.ThrowIfNull(memory);
        if (!double.IsFinite(nowSimHours) || nowSimHours < memory.OccurredAtSimHours)
            throw new ArgumentOutOfRangeException(nameof(nowSimHours), "Current simulation time cannot precede the memory.");
        if (!double.IsFinite(recencyHalfLifeHours) || recencyHalfLifeHours <= 0d)
            throw new ArgumentOutOfRangeException(nameof(recencyHalfLifeHours));

        float repetition = MathF.Min(1f, MathF.Log2(memory.RepetitionCount + 1f) / 6f);
        double ageHours = nowSimHours - memory.OccurredAtSimHours;
        float recency = (float)Math.Pow(0.5d, ageHours / recencyHalfLifeHours);
        return 0.25f * memory.EmotionalIntensity
             + 0.25f * memory.PersonalRelevance
             + 0.15f * repetition
             + 0.15f * recency
             + 0.20f * memory.ConsequenceMagnitude;
    }
}
