using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.Persistence;

/// <summary>Top-level save document. Versioned for migration.</summary>
public sealed class SaveDocument
{
    public int Version { get; set; } = 1;
    public double GameTimeSeconds { get; set; }
    public double RealTimeSeconds { get; set; }
    public List<SavedNpc> Npcs { get; set; } = new();
    public List<string> Regions { get; set; } = new();
}

public sealed class SavedNpc
{
    public string Id { get; set; } = string.Empty;
    public string GivenName { get; set; } = string.Empty;
    public string FamilyName { get; set; } = string.Empty;
    public string Species { get; set; } = "Human";
    public float Height { get; set; }
    public float Build { get; set; }
    public string Palette { get; set; } = "default";
    public float Openness { get; set; }
    public float Conscientiousness { get; set; }
    public float Extraversion { get; set; }
    public float Agreeableness { get; set; }
    public float Neuroticism { get; set; }
    public int Tier { get; set; }
    // Stage 2 needs (provisional persistence)
    public float Hunger { get; set; } = 1f;
    public float Thirst { get; set; } = 1f;
    public float Energy { get; set; } = 1f;
}
