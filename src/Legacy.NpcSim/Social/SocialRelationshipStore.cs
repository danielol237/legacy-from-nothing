namespace Legacy.NpcSim.Social;

/// <summary>One NPC's directional view of another person.</summary>
public sealed class RelationshipDimensions
{
    public float Trust { get; internal set; } = 0.5f;
    public float Familiarity { get; internal set; }
    public float Affection { get; internal set; }
    public float Respect { get; internal set; } = 0.5f;
    public float Resentment { get; internal set; }
    public float Admiration { get; internal set; }
    public float Dependence { get; internal set; }
    public float Rivalry { get; internal set; }
    public double LastInteractionSimHours { get; internal set; }
    public int MeaningfulInteractionCount { get; internal set; }

    internal void ApplyInteraction(float personalValence, float respectSignal, float dependenceSignal, double nowSimHours, NpcRecord other)
    {
        float positive = MathF.Max(0f, personalValence);
        float negative = MathF.Max(0f, -personalValence);
        MeaningfulInteractionCount++;
        float repetition = MathF.Min(1f, MeaningfulInteractionCount / 10f);
        Familiarity = Clamp(Familiarity + 0.035f * (1f - Familiarity));
        Trust = Clamp(Trust + 0.06f * personalValence * (1f - MathF.Abs(Trust - 0.5f)));
        Affection = Clamp(Affection + 0.035f * (positive - negative * 0.45f) * (0.65f + Familiarity));
        Resentment = Clamp(Resentment + 0.075f * negative - 0.018f * positive * (1f - Resentment));
        Respect = Clamp(Respect + 0.04f * respectSignal + 0.015f * personalValence);
        Admiration = Clamp(Admiration + 0.035f * positive * (0.4f + other.Personality.Openness) - 0.02f * negative);
        Dependence = Clamp(Dependence + 0.04f * MathF.Max(0f, dependenceSignal - 0.15f)
            * (0.5f + repetition) - 0.01f * (1f - dependenceSignal));
        Rivalry = Clamp(Rivalry + 0.035f * negative * (1f - other.Personality.Agreeableness)
            - 0.01f * positive * (1f - Rivalry));
        LastInteractionSimHours = nowSimHours;
    }

    internal void Restore(float trust, float familiarity, float affection, float respect, float resentment,
        float admiration, float dependence, float rivalry, double lastInteractionSimHours, int meaningfulInteractionCount)
    {
        Trust = trust; Familiarity = familiarity; Affection = affection; Respect = respect; Resentment = resentment;
        Admiration = admiration; Dependence = dependence; Rivalry = rivalry;
        LastInteractionSimHours = lastInteractionSimHours; MeaningfulInteractionCount = meaningfulInteractionCount;
    }

    private static float Clamp(float value) => Math.Clamp(value, 0f, 1f);
}

public sealed class SocialRelationshipStore
{
    private readonly Dictionary<string, RelationshipDimensions> _byNpc = new(StringComparer.Ordinal);
    public int Count => _byNpc.Count;
    public IEnumerable<KeyValuePair<string, RelationshipDimensions>> Entries => _byNpc;

    public RelationshipDimensions GetOrCreate(string npcId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(npcId);
        if (!_byNpc.TryGetValue(npcId, out var relationship))
        {
            relationship = new RelationshipDimensions();
            _byNpc.Add(npcId, relationship);
        }
        return relationship;
    }

    public bool TryGet(string npcId, out RelationshipDimensions? relationship) => _byNpc.TryGetValue(npcId, out relationship);

    public void Clear() => _byNpc.Clear();
}
