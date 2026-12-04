namespace Legacy.NpcSim.Identity;

/// <summary>Personality profile (traits, temperament). Values typically 0..1.</summary>
public sealed class NpcPersonality
{
    private float _openness = 0.5f;
    private float _conscientiousness = 0.5f;
    private float _extraversion = 0.5f;
    private float _agreeableness = 0.5f;
    private float _neuroticism = 0.5f;

    public float Openness
    {
        get => _openness;
        set => _openness = Math.Clamp(value, 0f, 1f);
    }

    public float Conscientiousness
    {
        get => _conscientiousness;
        set => _conscientiousness = Math.Clamp(value, 0f, 1f);
    }

    public float Extraversion
    {
        get => _extraversion;
        set => _extraversion = Math.Clamp(value, 0f, 1f);
    }

    public float Agreeableness
    {
        get => _agreeableness;
        set => _agreeableness = Math.Clamp(value, 0f, 1f);
    }

    public float Neuroticism
    {
        get => _neuroticism;
        set => _neuroticism = Math.Clamp(value, 0f, 1f);
    }
}
