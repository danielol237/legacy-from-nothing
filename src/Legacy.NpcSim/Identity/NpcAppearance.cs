namespace Legacy.NpcSim.Identity;

/// <summary>Appearance descriptors (data-only; Unity maps to assets later).</summary>
public sealed class NpcAppearance
{
    public float Height { get; set; } = 1.0f;
    public float Build { get; set; } = 1.0f;
    public string Palette { get; set; } = "default";
}
