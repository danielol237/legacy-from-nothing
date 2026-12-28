using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.Memory;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Social;

namespace Legacy.NpcSim.Persistence;

public enum LoadStatus
{
    Success,
    MissingFile,
    CorruptFile,
    UnsupportedVersion,
    InvalidDocument
}

public sealed class LoadResult
{
    public LoadStatus Status { get; init; }
    public SaveDocument? Document { get; init; }
    public bool IsSuccess => Status == LoadStatus.Success && Document is not null;
}

/// <summary>Version-aware JSON save/load with atomic writes and safe recovery.</summary>
public static class SaveLoadService
{
    public const int CurrentVersion = 5;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static void Save(string path, SaveDocument document)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path required.", nameof(path));
        if (document is null) throw new ArgumentNullException(nameof(document));

        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var tmp = path + ".tmp";
        try
        {
            var json = JsonSerializer.Serialize(document, Options);
            File.WriteAllText(tmp, json);

            if (File.Exists(path))
            {
                File.Replace(tmp, path, path + ".bak", ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(tmp, path);
            }
        }
        catch
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* best effort */ }
            throw;
        }
    }

    public static SaveDocument? TryLoad(string path) => TryLoad(path, out _).Document;

    public static LoadResult TryLoad(string path, out LoadStatus status)
    {
        status = LoadStatus.MissingFile;
        if (string.IsNullOrWhiteSpace(path))
        {
            status = LoadStatus.InvalidDocument;
            return new LoadResult { Status = status };
        }
        if (!File.Exists(path))
        {
            // try backup then temp
            var bak = path + ".bak";
            if (File.Exists(bak))
            {
                var r = TryReadDocument(bak, out var s);
                if (r is not null) { status = LoadStatus.Success; return new LoadResult { Status = status, Document = r }; }
            }
            var tmp = path + ".tmp";
            if (File.Exists(tmp))
            {
                var r = TryReadDocument(tmp, out var s);
                if (r is not null) { status = LoadStatus.Success; return new LoadResult { Status = status, Document = r }; }
            }
            return new LoadResult { Status = LoadStatus.MissingFile };
        }

        var result = TryReadDocument(path, out var st, allowMigrationPersist: true);
        if (result is not null)
        {
            status = LoadStatus.Success;
            return new LoadResult { Status = status, Document = result };
        }
        status = st;

        // recovery attempts
        var backup = path + ".bak";
        if (File.Exists(backup))
        {
            var r = TryReadDocument(backup, out var s);
            if (r is not null)
            {
                status = LoadStatus.Success;
                return new LoadResult { Status = status, Document = r };
            }
        }
        var temporary = path + ".tmp";
        if (File.Exists(temporary))
        {
            var r = TryReadDocument(temporary, out var s);
            if (r is not null)
            {
                status = LoadStatus.Success;
                return new LoadResult { Status = status, Document = r };
            }
        }
        return new LoadResult { Status = status };
    }

    private static SaveDocument? TryReadDocument(string path, out LoadStatus status, bool allowMigrationPersist = false)
    {
        status = LoadStatus.CorruptFile;
        var migrated = false;
        try
        {
            var json = File.ReadAllText(path);
            var doc = JsonSerializer.Deserialize<SaveDocument>(json, Options);
            if (doc is null)
            {
                status = LoadStatus.InvalidDocument;
                return null;
            }
            if (doc.Version <= 0 || doc.Version > CurrentVersion)
            {
                status = LoadStatus.UnsupportedVersion;
                return null;
            }

            // Migrate from version 1 if needed
            if (doc.Version == 1)
            {
                doc = MigrateV1ToV2(doc);
                migrated = true;
            }

            // Migrate from version 2 if needed
            if (doc.Version == 2)
            {
                doc = MigrateV2ToV3(doc);
                migrated = true;
            }

            if (doc.Version == 3)
            {
                doc = MigrateV3ToV4(doc);
                migrated = true;
            }

            if (doc.Version == 4)
            {
                doc = MigrateV4ToV5(doc);
                migrated = true;
            }

            // null-safety
            doc.Npcs ??= new();
            doc.Regions ??= new();
            double currentSimHours = doc.RealTimeSeconds / 150d;
            if (!double.IsFinite(doc.RealTimeSeconds) || doc.RealTimeSeconds < 0d
                || !double.IsFinite(doc.GameTimeSeconds) || doc.GameTimeSeconds < 0d)
            { status = LoadStatus.InvalidDocument; return null; }

            // validate NPCs
            var seen = new HashSet<NpcId>();
            foreach (var n in doc.Npcs)
            {
                if (n is null) { status = LoadStatus.InvalidDocument; return null; }
                if (string.IsNullOrWhiteSpace(n.Id) || !NpcId.TryParse(n.Id, out var parsedId))
                { status = LoadStatus.InvalidDocument; return null; }
                if (!seen.Add(parsedId)) { status = LoadStatus.InvalidDocument; return null; }
                if (!Enum.IsDefined(typeof(Core.SimulationTier), n.Tier))
                { status = LoadStatus.InvalidDocument; return null; }
                n.Memories ??= new(); n.Relationships ??= new(); n.Habits ??= new();
                n.EmotionalMemories ??= new(); n.SemanticBeliefs ??= new();
                if (!float.IsFinite(n.PositionX) || !float.IsFinite(n.PositionY)
                    || string.IsNullOrWhiteSpace(n.LocationId) || string.IsNullOrWhiteSpace(n.CurrentActivity)
                    || !double.IsFinite(n.SocialInteractionReadyAtSimHours) || n.SocialInteractionReadyAtSimHours < 0d
                    || !Enum.IsDefined(typeof(SocialContactState), n.LastSocialContactState) || n.SocialActionCount < 0
                    || n.LastSocialIntent is { } intent && !Enum.IsDefined(typeof(SocialIntent), intent)
                    || n.LastSocialOutcome is { } outcome && !Enum.IsDefined(typeof(SocialOutcomeKind), outcome)
                    || !Unit(n.Openness) || !Unit(n.Conscientiousness) || !Unit(n.Extraversion)
                    || !Unit(n.Agreeableness) || !Unit(n.Neuroticism))
                { status = LoadStatus.InvalidDocument; return null; }

                // Validate need values
                if (!float.IsFinite(n.Hunger) || n.Hunger < 0f || n.Hunger > 1f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.Thirst) || n.Thirst < 0f || n.Thirst > 1f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.Energy) || n.Energy < 0f || n.Energy > 1f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.Hygiene) || n.Hygiene < 0f || n.Hygiene > 1f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.Social) || n.Social < 0f || n.Social > 1f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.Safety) || n.Safety < 0f || n.Safety > 1f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.Purpose) || n.Purpose < 0f || n.Purpose > 1f) { status = LoadStatus.InvalidDocument; return null; }

                // Validate decay rates
                if (!float.IsFinite(n.HungerDecay) || n.HungerDecay < 0f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.ThirstDecay) || n.ThirstDecay < 0f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.EnergyDecay) || n.EnergyDecay < 0f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.HygieneDecay) || n.HygieneDecay < 0f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.SocialDecay) || n.SocialDecay < 0f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.SafetyDecay) || n.SafetyDecay < 0f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.PurposeDecay) || n.PurposeDecay < 0f) { status = LoadStatus.InvalidDocument; return null; }

                // Validate thresholds
                if (!float.IsFinite(n.CriticalThreshold) || n.CriticalThreshold < 0f || n.CriticalThreshold > 1f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.ConcerningThreshold) || n.ConcerningThreshold < 0f || n.ConcerningThreshold > 1f) { status = LoadStatus.InvalidDocument; return null; }
                if (n.CriticalThreshold > n.ConcerningThreshold) { status = LoadStatus.InvalidDocument; return null; }

                // Validate interaction multipliers
                if (!float.IsFinite(n.LowEnergyHungerThirstMultiplier) || n.LowEnergyHungerThirstMultiplier < 0f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.LowEnergyThreshold) || n.LowEnergyThreshold < 0f || n.LowEnergyThreshold > 1f) { status = LoadStatus.InvalidDocument; return null; }
                if (!float.IsFinite(n.CriticalSocialPurposeDecayPerHour) || n.CriticalSocialPurposeDecayPerHour < 0f) { status = LoadStatus.InvalidDocument; return null; }

                // Validate schedule blocks
                if (n.DailyRoutine is not null)
                {
                    foreach (var b in n.DailyRoutine)
                    {
                        if (b is null) { status = LoadStatus.InvalidDocument; return null; }
                        if (!Enum.IsDefined(typeof(Schedule.ActivityType), b.Activity)) { status = LoadStatus.InvalidDocument; return null; }
                        if (b.StartSecondOfDay < 0 || b.StartSecondOfDay >= 86400) { status = LoadStatus.InvalidDocument; return null; }
                        if (b.EndSecondOfDay < 0 || b.EndSecondOfDay > 86400) { status = LoadStatus.InvalidDocument; return null; }
                        if (b.StartSecondOfDay >= b.EndSecondOfDay) { status = LoadStatus.InvalidDocument; return null; }
                    }
                }

                // Validate task stack
                if (n.TaskStack is not null)
                {
                    foreach (var t in n.TaskStack)
                    {
                        if (!Enum.IsDefined(typeof(Schedule.ActivityType), t)) { status = LoadStatus.InvalidDocument; return null; }
                    }
                }

                // Validate AI
                if (n.CurrentPlan is not null)
                {
                    foreach (var a in n.CurrentPlan)
                    {
                        if (a is null || string.IsNullOrWhiteSpace(a.Name)) { status = LoadStatus.InvalidDocument; return null; }
                        if (!float.IsFinite(a.Cost) || a.Cost < 0f) { status = LoadStatus.InvalidDocument; return null; }
                    }
                }
                if (n.PlanIndex < 0 || (n.CurrentPlan is not null && n.PlanIndex > n.CurrentPlan.Count)) { status = LoadStatus.InvalidDocument; return null; }
            }

            var knownIds = new HashSet<string>(doc.Npcs.Select(n => NpcId.TryParse(n.Id, out var id) ? id.ToString() : string.Empty), StringComparer.Ordinal);
            foreach (var n in doc.Npcs)
            {
                var memoryIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var memory in n.Memories)
                {
                    if (memory is null || string.IsNullOrWhiteSpace(memory.Id) || !memoryIds.Add(memory.Id)
                        || string.IsNullOrWhiteSpace(memory.Summary) || !Enum.IsDefined(typeof(MemoryProvenance), memory.Provenance)
                        || !double.IsFinite(memory.OccurredAtSimHours) || memory.OccurredAtSimHours < 0d
                        || memory.OccurredAtSimHours > currentSimHours + 0.01d
                        || memory.RepetitionCount < 1 || !Unit(memory.EmotionalIntensity) || !Unit(memory.PersonalRelevance)
                        || !Unit(memory.ConsequenceMagnitude) || !Unit(memory.Confidence)
                        || !float.IsFinite(memory.Valence) || memory.Valence < -1f || memory.Valence > 1f
                        || memory.TargetId is not null && !HasNpcReference(memory.TargetId, knownIds))
                    { status = LoadStatus.InvalidDocument; return null; }
                }
                var relationIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var relation in n.Relationships)
                {
                    if (relation is null || string.IsNullOrWhiteSpace(relation.TargetId)
                        || SameNpcId(relation.TargetId, n.Id) || !HasNpcReference(relation.TargetId, knownIds)
                        || !relationIds.Add(NpcId.TryParse(relation.TargetId, out var targetId) ? targetId.ToString() : relation.TargetId)
                        || !Unit(relation.Trust) || !Unit(relation.Familiarity) || !Unit(relation.Affection)
                        || !Unit(relation.Respect) || !Unit(relation.Resentment) || !Unit(relation.Admiration)
                        || !Unit(relation.Dependence) || !Unit(relation.Rivalry)
                        || !double.IsFinite(relation.LastInteractionSimHours) || relation.LastInteractionSimHours < 0d
                        || relation.LastInteractionSimHours > currentSimHours + 0.01d
                        || relation.MeaningfulInteractionCount < 0)
                    { status = LoadStatus.InvalidDocument; return null; }
                }
                var habitKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var habit in n.Habits)
                {
                    if (habit is null || string.IsNullOrWhiteSpace(habit.Action) || string.IsNullOrWhiteSpace(habit.Context)
                        || !Unit(habit.Strength) || habit.Reinforcements < 0 || !double.IsFinite(habit.LastUpdatedSimHours)
                        || habit.LastUpdatedSimHours < 0d || habit.LastUpdatedSimHours > currentSimHours + 0.01d
                        || !habitKeys.Add(habit.Action + "\u001f" + habit.Context))
                    { status = LoadStatus.InvalidDocument; return null; }
                }
                var traceIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var trace in n.EmotionalMemories)
                {
                    if (trace is null || string.IsNullOrWhiteSpace(trace.Id) || !traceIds.Add(trace.Id)
                        || !Enum.IsDefined(typeof(EmotionType), trace.Emotion) || !Enum.IsDefined(typeof(MemoryProvenance), trace.Provenance)
                        || !Unit(trace.Intensity) || !float.IsFinite(trace.Valence) || trace.Valence < -1f || trace.Valence > 1f
                        || !double.IsFinite(trace.CreatedAtSimHours) || trace.CreatedAtSimHours < 0d
                        || !double.IsFinite(trace.LastTriggeredAtSimHours) || trace.LastTriggeredAtSimHours < trace.CreatedAtSimHours
                        || !double.IsFinite(trace.HalfLifeHours) || trace.HalfLifeHours <= 0d
                        || trace.CreatedAtSimHours > currentSimHours + 0.01d || trace.LastTriggeredAtSimHours > currentSimHours + 0.01d
                        || trace.SubjectId is not null && !HasNpcReference(trace.SubjectId, knownIds)
                        || trace.EventId is not null && string.IsNullOrWhiteSpace(trace.EventId))
                    { status = LoadStatus.InvalidDocument; return null; }
                }
                var beliefIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var belief in n.SemanticBeliefs)
                {
                    if (belief is null || string.IsNullOrWhiteSpace(belief.Id) || !beliefIds.Add(belief.Id)
                        || string.IsNullOrWhiteSpace(belief.Proposition) || !Enum.IsDefined(typeof(MemoryProvenance), belief.Provenance)
                        || !Unit(belief.Confidence) || !float.IsFinite(belief.Valence) || belief.Valence < -1f || belief.Valence > 1f
                        || belief.SupportingEvidenceCount < 0 || belief.ContradictingEvidenceCount < 0
                        || !double.IsFinite(belief.CreatedAtSimHours) || belief.CreatedAtSimHours < 0d
                        || !double.IsFinite(belief.LastUpdatedAtSimHours) || belief.LastUpdatedAtSimHours < belief.CreatedAtSimHours
                        || belief.CreatedAtSimHours > currentSimHours + 0.01d || belief.LastUpdatedAtSimHours > currentSimHours + 0.01d
                        || belief.SubjectId is not null && !HasNpcReference(belief.SubjectId, knownIds)
                        || belief.EvidenceIds is null || belief.EvidenceIds.Count > 8 || belief.EvidenceIds.Any(string.IsNullOrWhiteSpace))
                    { status = LoadStatus.InvalidDocument; return null; }
                }
            }

            status = LoadStatus.Success;

            // Persist a migrated document atomically so repeated loads of the same
            // original file yield a stable WorldId. Only the primary load path may
            // write; backup/temp recovery paths must never mutate files.
            if (allowMigrationPersist && migrated && doc.WorldId != Guid.Empty)
            {
                PersistMigratedAtomically(path, doc);
            }

            return doc;
        }
        catch (JsonException)
        {
            status = LoadStatus.CorruptFile;
            return null;
        }
        catch
        {
            status = LoadStatus.CorruptFile;
            return null;
        }
    }

    private static bool Unit(float value) => float.IsFinite(value) && value >= 0f && value <= 1f;
    private static bool HasNpcReference(string? value, HashSet<string> knownIds) =>
        NpcId.TryParse(value, out var id) && knownIds.Contains(id.ToString());
    private static bool SameNpcId(string left, string right) =>
        NpcId.TryParse(left, out var leftId) && NpcId.TryParse(right, out var rightId) && leftId == rightId;

    private static SaveDocument MigrateV1ToV2(SaveDocument v1)
    {
        var v2 = new SaveDocument
        {
            Version = 2,
            GameTimeSeconds = v1.GameTimeSeconds,
            RealTimeSeconds = v1.RealTimeSeconds,
            Regions = v1.Regions ?? new(),
            Npcs = new List<SavedNpc>()
        };

        foreach (var n in v1.Npcs ?? new())
        {
            if (n is null) continue;
            var migrated = new SavedNpc
            {
                Id = n.Id,
                GivenName = n.GivenName,
                FamilyName = n.FamilyName,
                Species = n.Species,
                Height = n.Height,
                Build = n.Build,
                Palette = n.Palette,
                Openness = n.Openness,
                Conscientiousness = n.Conscientiousness,
                Extraversion = n.Extraversion,
                Agreeableness = n.Agreeableness,
                Neuroticism = n.Neuroticism,
                Tier = n.Tier,
                // Stage 1 had only Hunger, Thirst, Energy - others default to 1
                Hunger = n.Hunger,
                Thirst = n.Thirst,
                Energy = n.Energy,
                Hygiene = 1f,
                Social = 1f,
                Safety = 1f,
                Purpose = 1f,
                // Default decay rates
                HungerDecay = 0.08f,
                ThirstDecay = 0.12f,
                EnergyDecay = 0.06f,
                HygieneDecay = 0.03f,
                SocialDecay = 0.05f,
                SafetyDecay = 0.02f,
                PurposeDecay = 0.04f,
                CriticalThreshold = 0.2f,
                ConcerningThreshold = 0.4f,
                // Configurable interaction multipliers (defaults)
                LowEnergyHungerThirstMultiplier = 1.25f,
                LowEnergyThreshold = 0.3f,
                CriticalSocialPurposeDecayPerHour = 0.01f,
                DailyRoutine = new List<SavedScheduleBlock>(),
                TaskStack = new List<string>(),
                CurrentPlan = new List<SavedPlanAction>(),
                PlanIndex = 0,
                PlanFailed = false
            };
            v2.Npcs.Add(migrated);
        }

        return v2;
    }

    /// <summary>
    /// Atomically persists a migrated save. The original file is only replaced after
    /// the new content is fully written to a temporary file, so an interrupted or
    /// failed write can never corrupt or destroy the original save.
    /// </summary>
    private static void PersistMigratedAtomically(string path, SaveDocument doc)
    {
        var tmp = path + ".migrate.tmp";
        try
        {
            var json = JsonSerializer.Serialize(doc, Options);
            File.WriteAllText(tmp, json);

            if (File.Exists(path))
                File.Replace(tmp, path, path + ".bak", ignoreMetadataErrors: true);
            else
                File.Move(tmp, path);
        }
        catch
        {
            // Best effort: migration still returns a valid in-memory document.
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* ignore */ }
        }
    }

    private static SaveDocument MigrateV2ToV3(SaveDocument v2)
    {
        var v3 = new SaveDocument
        {
            Version = 3,
            GameTimeSeconds = v2.GameTimeSeconds,
            RealTimeSeconds = v2.RealTimeSeconds,
            Regions = v2.Regions ?? new(),
            Npcs = v2.Npcs ?? new(),
            // New fields: generate new WorldId if missing, sequence starts at 0
            WorldId = Guid.NewGuid(),
            NextEventSequence = 0
        };

        return v3;
    }

    private static SaveDocument MigrateV3ToV4(SaveDocument v3)
    {
        v3.Version = 4;
        if (v3.RealTimeSeconds == 0d && v3.GameTimeSeconds > 0d)
            v3.RealTimeSeconds = v3.GameTimeSeconds / Core.WorldClock.GameSecondsPerRealSecond;
        v3.Npcs ??= new();
        foreach (var npc in v3.Npcs)
        {
            npc.Memories ??= new();
            npc.Relationships ??= new();
            npc.Habits ??= new();
            npc.LocationId ??= "public-space";
            npc.CurrentActivity ??= "idle";
        }
        return v3;
    }

    private static SaveDocument MigrateV4ToV5(SaveDocument v4)
    {
        v4.Version = 5;
        v4.Npcs ??= new();
        foreach (var npc in v4.Npcs)
        {
            npc.EmotionalMemories ??= new();
            npc.SemanticBeliefs ??= new();
        }
        return v4;
    }
}
