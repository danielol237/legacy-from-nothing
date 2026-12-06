using System;
using System.Collections.Generic;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.AI;

namespace Legacy.NpcSim.Persistence;

public sealed class SaveLoadOrchestrator : ISaveLoad
{
    private readonly World _world;

    public SaveLoadOrchestrator(World world)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
    }

    public SaveDocument BuildSnapshot()
    {
        var doc = new SaveDocument
        {
            Version = SaveLoadService.CurrentVersion,
            GameTimeSeconds = _world.Clock.GameTimeSeconds,
            RealTimeSeconds = _world.Clock.RealTimeSeconds,
            Npcs = new List<SavedNpc>(),
            Regions = new List<string>(), // placeholder for future region system
            // Stage 3A: World identity and sequence
            WorldId = _world.CausalHistory?.WorldId ?? Guid.Empty,
            NextEventSequence = _world.CausalHistory?.NextSequence ?? 0
        };

        foreach (var npc in _world.Npcs)
        {
            var saved = new SavedNpc
            {
                Id = npc.Identity.Id.ToString(),
                GivenName = npc.Identity.GivenName,
                FamilyName = npc.Identity.FamilyName,
                Species = npc.Identity.Species,
                Height = npc.Appearance.Height,
                Build = npc.Appearance.Build,
                Palette = npc.Appearance.Palette,
                Openness = npc.Personality.Openness,
                Conscientiousness = npc.Personality.Conscientiousness,
                Extraversion = npc.Personality.Extraversion,
                Agreeableness = npc.Personality.Agreeableness,
                Neuroticism = npc.Personality.Neuroticism,
                Tier = (int)npc.Tier,

                // All seven needs
                Hunger = npc.Needs.Get(NeedType.Hunger).Value,
                Thirst = npc.Needs.Get(NeedType.Thirst).Value,
                Energy = npc.Needs.Get(NeedType.Energy).Value,
                Hygiene = npc.Needs.Get(NeedType.Hygiene).Value,
                Social = npc.Needs.Get(NeedType.Social).Value,
                Safety = npc.Needs.Get(NeedType.Safety).Value,
                Purpose = npc.Needs.Get(NeedType.Purpose).Value,

                // Need configuration
                HungerDecay = npc.Needs.Get(NeedType.Hunger).DecayPerGameHour,
                ThirstDecay = npc.Needs.Get(NeedType.Thirst).DecayPerGameHour,
                EnergyDecay = npc.Needs.Get(NeedType.Energy).DecayPerGameHour,
                HygieneDecay = npc.Needs.Get(NeedType.Hygiene).DecayPerGameHour,
                SocialDecay = npc.Needs.Get(NeedType.Social).DecayPerGameHour,
                SafetyDecay = npc.Needs.Get(NeedType.Safety).DecayPerGameHour,
                PurposeDecay = npc.Needs.Get(NeedType.Purpose).DecayPerGameHour,

                // Thresholds (shared across needs)
                CriticalThreshold = npc.Needs.Get(NeedType.Hunger).CriticalThreshold,
                ConcerningThreshold = npc.Needs.Get(NeedType.Hunger).ConcerningThreshold,

                // Configurable interaction multipliers
                LowEnergyHungerThirstMultiplier = npc.Needs.LowEnergyHungerThirstMultiplier,
                LowEnergyThreshold = npc.Needs.LowEnergyThreshold,
                CriticalSocialPurposeDecayPerHour = npc.Needs.CriticalSocialPurposeDecayPerHour,

                // Schedule
                DailyRoutine = new List<SavedScheduleBlock>(),
                TaskStack = new List<string>(),

                // AI
                CurrentGoalType = npc.Ai.CurrentGoal?.Type.ToString(),
                CurrentGoalTargetNeed = npc.Ai.CurrentGoal?.TargetNeed,
                CurrentGoalUtility = npc.Ai.CurrentGoal?.Utility ?? 0f,
                CurrentPlan = new List<SavedPlanAction>(),
                PlanIndex = npc.Ai.PlanIndex,
                PlanFailed = npc.Ai.PlanFailed
            };

            // Daily routine
            foreach (var block in npc.Schedule.DailyRoutine)
            {
                saved.DailyRoutine.Add(new SavedScheduleBlock
                {
                    Activity = block.Activity.ToString(),
                    StartSecondOfDay = block.StartSecondOfDay,
                    EndSecondOfDay = block.EndSecondOfDay,
                    Interruptible = block.Interruptible
                });
            }

            // Task stack (bottom to top)
            var taskArray = npc.Schedule.TaskStack.ToArray();
            for (int i = taskArray.Length - 1; i >= 0; i--)
            {
                saved.TaskStack.Add(taskArray[i].ToString());
            }

            // Current plan
            foreach (var action in npc.Ai.CurrentPlan)
            {
                saved.CurrentPlan.Add(new SavedPlanAction
                {
                    Name = action.Name,
                    Cost = action.Cost
                });
            }

            doc.Npcs.Add(saved);
        }

        return doc;
    }

    public void ApplySnapshot(SaveDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        // Restore clock
        _world.Clock.SetTime(document.RealTimeSeconds);

        // Restore Stage 3A: World identity and sequence
        // Require CausalHistory system to exist before applying CHG identity metadata
        if (document.WorldId != Guid.Empty || document.NextEventSequence > 0)
        {
            if (_world.CausalHistory == null)
                throw new InvalidOperationException("Save contains CHG identity metadata but no CausalHistorySystem registered");
            _world.CausalHistory.RestoreWorldId(document.WorldId);
            _world.CausalHistory.RestoreNextSequence(document.NextEventSequence);
        }

        // Clear existing NPCs and restore
        // In a real implementation we'd match by ID and update, but for Stage 2 we replace
        var existingById = new Dictionary<string, NpcRecord>();
        foreach (var npc in _world.Npcs)
        {
            existingById[npc.Identity.Id.ToString()] = npc;
        }

        foreach (var saved in document.Npcs)
        {
            if (!NpcId.TryParse(saved.Id, out var id)) continue;

            NpcRecord npc;
            if (existingById.TryGetValue(saved.Id, out var existing))
            {
                npc = existing;
            }
            else
            {
                var identity = new NpcIdentity(id)
                {
                    GivenName = saved.GivenName,
                    FamilyName = saved.FamilyName,
                    Species = saved.Species
                };
                npc = new NpcRecord(identity);
                _world.AddNpc(npc);
            }

            // Restore identity
            npc.Appearance.Height = saved.Height;
            npc.Appearance.Build = saved.Build;
            npc.Appearance.Palette = saved.Palette;

            npc.Personality.Openness = saved.Openness;
            npc.Personality.Conscientiousness = saved.Conscientiousness;
            npc.Personality.Extraversion = saved.Extraversion;
            npc.Personality.Agreeableness = saved.Agreeableness;
            npc.Personality.Neuroticism = saved.Neuroticism;

            npc.Tier = (SimulationTier)saved.Tier;

            // Restore all seven needs
            npc.Needs.Get(NeedType.Hunger).Value = saved.Hunger;
            npc.Needs.Get(NeedType.Thirst).Value = saved.Thirst;
            npc.Needs.Get(NeedType.Energy).Value = saved.Energy;
            npc.Needs.Get(NeedType.Hygiene).Value = saved.Hygiene;
            npc.Needs.Get(NeedType.Social).Value = saved.Social;
            npc.Needs.Get(NeedType.Safety).Value = saved.Safety;
            npc.Needs.Get(NeedType.Purpose).Value = saved.Purpose;

            npc.Needs.Get(NeedType.Hunger).DecayPerGameHour = saved.HungerDecay;
            npc.Needs.Get(NeedType.Thirst).DecayPerGameHour = saved.ThirstDecay;
            npc.Needs.Get(NeedType.Energy).DecayPerGameHour = saved.EnergyDecay;
            npc.Needs.Get(NeedType.Hygiene).DecayPerGameHour = saved.HygieneDecay;
            npc.Needs.Get(NeedType.Social).DecayPerGameHour = saved.SocialDecay;
            npc.Needs.Get(NeedType.Safety).DecayPerGameHour = saved.SafetyDecay;
            npc.Needs.Get(NeedType.Purpose).DecayPerGameHour = saved.PurposeDecay;

            foreach (var n in npc.Needs.All.Values)
            {
                n.SetThresholds(saved.CriticalThreshold, saved.ConcerningThreshold);
            }

            // Restore configurable interaction multipliers
            npc.Needs.LowEnergyHungerThirstMultiplier = saved.LowEnergyHungerThirstMultiplier;
            npc.Needs.LowEnergyThreshold = saved.LowEnergyThreshold;
            npc.Needs.CriticalSocialPurposeDecayPerHour = saved.CriticalSocialPurposeDecayPerHour;

            // Restore schedule
            npc.Schedule.DailyRoutine.Clear();
            foreach (var b in saved.DailyRoutine)
            {
                if (Enum.TryParse<ActivityType>(b.Activity, out var act))
                {
                    npc.Schedule.DailyRoutine.Add(new ScheduleBlock
                    {
                        Activity = act,
                        StartSecondOfDay = b.StartSecondOfDay,
                        EndSecondOfDay = b.EndSecondOfDay,
                        Interruptible = b.Interruptible
                    });
                }
            }

            npc.Schedule.ClearTasks();
            npc.Schedule.SetTaskStack(saved.TaskStack);

            // Restore AI
            npc.Ai.CurrentGoal = null;
            if (!string.IsNullOrWhiteSpace(saved.CurrentGoalType) &&
                Enum.TryParse<GoalType>(saved.CurrentGoalType, out var gtype))
            {
                npc.Ai.CurrentGoal = new Goal
                {
                    Type = gtype,
                    TargetNeed = saved.CurrentGoalTargetNeed ?? string.Empty,
                    Utility = saved.CurrentGoalUtility
                };
            }

            npc.Ai.RestorePlan(saved.CurrentPlan, saved.PlanIndex, saved.PlanFailed);
        }
    }
}
