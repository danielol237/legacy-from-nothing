using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.Persistence;

/// <summary>Top-level save document. Versioned for migration.</summary>
public sealed class SaveDocument
{
    public int Version { get; set; } = 3; // Incremented for Stage 3A
    public double GameTimeSeconds { get; set; }
    public double RealTimeSeconds { get; set; }
    public List<SavedNpc> Npcs { get; set; } = new();
    public List<string> Regions { get; set; } = new();

    // Stage 3A: World identity and sequence persistence
    public Guid WorldId { get; set; } = Guid.Empty;
    public long NextEventSequence { get; set; } = 0;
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

    // Stage 2 needs (all seven)
    public float Hunger { get; set; } = 1f;
    public float Thirst { get; set; } = 1f;
    public float Energy { get; set; } = 1f;
    public float Hygiene { get; set; } = 1f;
    public float Social { get; set; } = 1f;
    public float Safety { get; set; } = 1f;
    public float Purpose { get; set; } = 1f;

    // Need configuration
    public float HungerDecay { get; set; } = 0.08f;
    public float ThirstDecay { get; set; } = 0.12f;
    public float EnergyDecay { get; set; } = 0.06f;
    public float HygieneDecay { get; set; } = 0.03f;
    public float SocialDecay { get; set; } = 0.05f;
    public float SafetyDecay { get; set; } = 0.02f;
    public float PurposeDecay { get; set; } = 0.04f;

    // Need thresholds
    public float CriticalThreshold { get; set; } = 0.2f;
    public float ConcerningThreshold { get; set; } = 0.4f;

    // Configurable interaction multipliers
    public float LowEnergyHungerThirstMultiplier { get; set; } = 1.25f;
    public float LowEnergyThreshold { get; set; } = 0.3f;
    public float CriticalSocialPurposeDecayPerHour { get; set; } = 0.01f;

    // Schedule
    public List<SavedScheduleBlock> DailyRoutine { get; set; } = new();
    public List<string> TaskStack { get; set; } = new();

    // AI
    public string? CurrentGoalType { get; set; }
    public string? CurrentGoalTargetNeed { get; set; }
    public float CurrentGoalUtility { get; set; }
    public List<SavedPlanAction> CurrentPlan { get; set; } = new();
    public int PlanIndex { get; set; }
    public bool PlanFailed { get; set; }
}

public sealed class SavedScheduleBlock
{
    public string Activity { get; set; } = string.Empty;
    public int StartSecondOfDay { get; set; }
    public int EndSecondOfDay { get; set; }
    public bool Interruptible { get; set; } = true;
}

public sealed class SavedPlanAction
{
    public string Name { get; set; } = string.Empty;
    public float Cost { get; set; } = 1f;
}
