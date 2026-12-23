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

    internal void ApplyInteraction(float personalValence, NpcRecord other)
    {
        float positive = MathF.Max(0f, personalValence);
        float negative = MathF.Max(0f, -personalValence);
        Familiarity = Clamp(Familiarity + 0.08f);
        Trust = Clamp(Trust + 0.08f * personalValence);
        Affection = Clamp(Affection + 0.05f * personalValence);
        Resentment = Clamp(Resentment + 0.10f * negative - 0.025f * positive);
        Respect = Clamp(Respect + 0.06f * (other.Personality.Conscientiousness - 0.5f) + 0.03f * personalValence);
        Admiration = Clamp(Admiration + 0.05f * positive * other.Personality.Openness - 0.03f * negative);
        Rivalry = Clamp(Rivalry + 0.04f * negative * (1f - other.Personality.Agreeableness));
    }

    private static float Clamp(float value) => Math.Clamp(value, 0f, 1f);
}

public sealed class SocialRelationshipStore
{
    private readonly Dictionary<string, RelationshipDimensions> _byNpc = new(StringComparer.Ordinal);
    public int Count => _byNpc.Count;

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
}
