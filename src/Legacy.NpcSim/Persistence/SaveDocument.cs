using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.Persistence;

/// <summary>Top-level save document. Versioned for migration.</summary>
public sealed class SaveDocument
{
    public int Version { get; set; } = 5;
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

    public float PositionX { get; set; }
    public float PositionY { get; set; }
    public string LocationId { get; set; } = "public-space";
    public string CurrentActivity { get; set; } = "idle";
    public bool SociallyAvailable { get; set; } = true;
    public double SocialInteractionReadyAtSimHours { get; set; }
    public int LastSocialContactState { get; set; }
    public long SocialActionCount { get; set; }
    public int? LastSocialIntent { get; set; }
    public int? LastSocialOutcome { get; set; }
    public List<SavedMemory> Memories { get; set; } = new();
    public List<SavedRelationship> Relationships { get; set; } = new();
    public List<SavedHabit> Habits { get; set; } = new();
    public List<SavedEmotionalTrace> EmotionalMemories { get; set; } = new();
    public List<SavedSemanticBelief> SemanticBeliefs { get; set; } = new();
}

public sealed class SavedMemory
{
    public string Id { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public int Provenance { get; set; }
    public double OccurredAtSimHours { get; set; }
    public float EmotionalIntensity { get; set; }
    public float PersonalRelevance { get; set; }
    public int RepetitionCount { get; set; } = 1;
    public float ConsequenceMagnitude { get; set; }
    public bool Protected { get; set; }
    public string SituationTag { get; set; } = string.Empty;
    public string? TargetId { get; set; }
    public string? LocationId { get; set; }
    public float Valence { get; set; }
    public float Confidence { get; set; } = 1f;
}

public sealed class SavedRelationship
{
    public string TargetId { get; set; } = string.Empty;
    public float Trust { get; set; } = 0.5f;
    public float Familiarity { get; set; }
    public float Affection { get; set; }
    public float Respect { get; set; } = 0.5f;
    public float Resentment { get; set; }
    public float Admiration { get; set; }
    public float Dependence { get; set; }
    public float Rivalry { get; set; }
    public double LastInteractionSimHours { get; set; }
    public int MeaningfulInteractionCount { get; set; }
}

public sealed class SavedHabit
{
    public string Action { get; set; } = string.Empty;
    public string Context { get; set; } = string.Empty;
    public float Strength { get; set; }
    public int Reinforcements { get; set; }
    public double LastUpdatedSimHours { get; set; }
}

public sealed class SavedEmotionalTrace
{
    public string Id { get; set; } = string.Empty;
    public int Emotion { get; set; }
    public string? SubjectId { get; set; }
    public string? LocationId { get; set; }
    public string? EventId { get; set; }
    public float Intensity { get; set; }
    public float Valence { get; set; }
    public double CreatedAtSimHours { get; set; }
    public double LastTriggeredAtSimHours { get; set; }
    public double HalfLifeHours { get; set; } = 168d;
    public bool Protected { get; set; }
    public int Provenance { get; set; }
}

public sealed class SavedSemanticBelief
{
    public string Id { get; set; } = string.Empty;
    public string Proposition { get; set; } = string.Empty;
    public string? SubjectId { get; set; }
    public string? Context { get; set; }
    public float Valence { get; set; }
    public float Confidence { get; set; }
    public int Provenance { get; set; }
    public int SupportingEvidenceCount { get; set; }
    public int ContradictingEvidenceCount { get; set; }
    public double CreatedAtSimHours { get; set; }
    public double LastUpdatedAtSimHours { get; set; }
    public bool Protected { get; set; }
    public List<string> EvidenceIds { get; set; } = new();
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
