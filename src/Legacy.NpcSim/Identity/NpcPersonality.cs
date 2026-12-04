namespace Legacy.NpcSim.Identity;

/// <summary>Personality profile (traits, temperament). Values typically 0..1.</summary>
public sealed class NpcPersonality
{
    public float Openness { get; set; } = 0.5f;
    public float Conscientiousness { get; set; } = 0.5f;
    public float Extraversion { get; set; } = 0.5f;
    public float Agreeableness { get; set; } = 0.5f;
    public float Neuroticism { get; set; } = 0.5f;
}
