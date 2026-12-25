using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Persistence;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class Stage2PersistenceTests
{
    [Fact]
    public void SaveLoadRoundTrip_AllSevenNeeds()
    {
        var w = new World();
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Hunger).Value = 0.3f;
        npc.Needs.Get(NeedType.Thirst).Value = 0.4f;
        npc.Needs.Get(NeedType.Energy).Value = 0.5f;
        npc.Needs.Get(NeedType.Hygiene).Value = 0.6f;
        npc.Needs.Get(NeedType.Social).Value = 0.7f;
        npc.Needs.Get(NeedType.Safety).Value = 0.8f;
        npc.Needs.Get(NeedType.Purpose).Value = 0.9f;
        w.AddNpc(npc);

        var orchestrator = new SaveLoadOrchestrator(w);
        var doc = orchestrator.BuildSnapshot();

        var tmp = Path.GetTempFileName();
        try
        {
            SaveLoadService.Save(tmp, doc);
            var loaded = SaveLoadService.TryLoad(tmp);
            Assert.NotNull(loaded);
            Assert.Equal(1, loaded!.Npcs.Count);
            var savedNpc = loaded.Npcs[0];
            Assert.Equal(0.3f, savedNpc.Hunger, 3);
            Assert.Equal(0.4f, savedNpc.Thirst, 3);
            Assert.Equal(0.5f, savedNpc.Energy, 3);
            Assert.Equal(0.6f, savedNpc.Hygiene, 3);
            Assert.Equal(0.7f, savedNpc.Social, 3);
            Assert.Equal(0.8f, savedNpc.Safety, 3);
            Assert.Equal(0.9f, savedNpc.Purpose, 3);

            // Apply to new world
            var w2 = new World();
            var orch2 = new SaveLoadOrchestrator(w2);
            orch2.ApplySnapshot(loaded);
            Assert.Single(w2.Npcs);
            var restored = w2.Npcs[0];
            Assert.Equal(0.3f, restored.Needs.Get(NeedType.Hunger).Value, 3);
            Assert.Equal(0.4f, restored.Needs.Get(NeedType.Thirst).Value, 3);
            Assert.Equal(0.5f, restored.Needs.Get(NeedType.Energy).Value, 3);
            Assert.Equal(0.6f, restored.Needs.Get(NeedType.Hygiene).Value, 3);
            Assert.Equal(0.7f, restored.Needs.Get(NeedType.Social).Value, 3);
            Assert.Equal(0.8f, restored.Needs.Get(NeedType.Safety).Value, 3);
            Assert.Equal(0.9f, restored.Needs.Get(NeedType.Purpose).Value, 3);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void SaveLoadRoundTrip_InteractionMultipliers()
    {
        var w = new World();
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Needs.LowEnergyHungerThirstMultiplier = 2.5f;
        npc.Needs.LowEnergyThreshold = 0.4f;
        npc.Needs.CriticalSocialPurposeDecayPerHour = 0.05f;
        w.AddNpc(npc);

        var orchestrator = new SaveLoadOrchestrator(w);
        var doc = orchestrator.BuildSnapshot();

        var tmp = Path.GetTempFileName();
        try
        {
            SaveLoadService.Save(tmp, doc);
            var loaded = SaveLoadService.TryLoad(tmp);
            Assert.NotNull(loaded);
            var savedNpc = loaded!.Npcs[0];
            Assert.Equal(2.5f, savedNpc.LowEnergyHungerThirstMultiplier, 3);
            Assert.Equal(0.4f, savedNpc.LowEnergyThreshold, 3);
            Assert.Equal(0.05f, savedNpc.CriticalSocialPurposeDecayPerHour, 3);

            // Apply to new world
            var w2 = new World();
            var orch2 = new SaveLoadOrchestrator(w2);
            orch2.ApplySnapshot(loaded);
            var restored = w2.Npcs[0];
            Assert.Equal(2.5f, restored.Needs.LowEnergyHungerThirstMultiplier, 3);
            Assert.Equal(0.4f, restored.Needs.LowEnergyThreshold, 3);
            Assert.Equal(0.05f, restored.Needs.CriticalSocialPurposeDecayPerHour, 3);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void SaveLoadRoundTrip_ScheduleAndAI()
    {
        var w = new World();
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Schedule.DailyRoutine.Add(new ScheduleBlock { Activity = ActivityType.Sleep, StartSecondOfDay = 0, EndSecondOfDay = 28800 });
        npc.Schedule.PushTask(ActivityType.Sleep);
        npc.Schedule.Interrupt(ActivityType.Eat);
        npc.Ai.CurrentGoal = new Goal { Type = GoalType.SatisfyNeed, TargetNeed = "Hunger", Utility = 3f };
        npc.Ai.CurrentPlan.Add(new PlanAction { Name = "Eat", Cost = 1f });
        w.AddNpc(npc);

        var orchestrator = new SaveLoadOrchestrator(w);
        var doc = orchestrator.BuildSnapshot();

        var tmp = Path.GetTempFileName();
        try
        {
            SaveLoadService.Save(tmp, doc);
            var loaded = SaveLoadService.TryLoad(tmp);
            Assert.NotNull(loaded);
            var savedNpc = loaded!.Npcs[0];
            Assert.Single(savedNpc.DailyRoutine);
            Assert.Equal("Sleep", savedNpc.DailyRoutine[0].Activity);
            Assert.Equal(2, savedNpc.TaskStack.Count);
            Assert.Equal("Sleep", savedNpc.TaskStack[0]); // bottom
            Assert.Equal("Eat", savedNpc.TaskStack[1]);   // top
            Assert.NotNull(savedNpc.CurrentGoalType);
            Assert.Equal("SatisfyNeed", savedNpc.CurrentGoalType);
            Assert.Equal("Hunger", savedNpc.CurrentGoalTargetNeed);
            Assert.Single(savedNpc.CurrentPlan);
            Assert.Equal("Eat", savedNpc.CurrentPlan[0].Name);

            // Apply to new world
            var w2 = new World();
            var orch2 = new SaveLoadOrchestrator(w2);
            orch2.ApplySnapshot(loaded);
            var restored = w2.Npcs[0];
            Assert.Single(restored.Schedule.DailyRoutine);
            Assert.Equal(ActivityType.Sleep, restored.Schedule.DailyRoutine[0].Activity);
            Assert.Equal(2, restored.Schedule.TaskStack.Count);
            Assert.Equal(ActivityType.Sleep, restored.Schedule.TaskStack.ElementAt(1)); // bottom
            Assert.Equal(ActivityType.Eat, restored.Schedule.TaskStack.ElementAt(0));   // top
            Assert.NotNull(restored.Ai.CurrentGoal);
            Assert.Equal(GoalType.SatisfyNeed, restored.Ai.CurrentGoal.Type);
            Assert.Equal("Hunger", restored.Ai.CurrentGoal.TargetNeed);
            Assert.Single(restored.Ai.CurrentPlan);
            Assert.Equal("Eat", restored.Ai.CurrentPlan[0].Name);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void LoadV1Save_MigratesCorrectly()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            // Create a V1-style save document
            var v1Json = @"{
  ""version"": 1,
  ""gameTimeSeconds"": 1000,
  ""realTimeSeconds"": 42,
  ""npcs"": [
    {
      ""id"": """ + NpcId.New() + @""",
      ""givenName"": ""Test"",
      ""familyName"": ""NPC"",
      ""species"": ""Human"",
      ""height"": 1.0,
      ""build"": 1.0,
      ""palette"": ""default"",
      ""openness"": 0.5,
      ""conscientiousness"": 0.5,
      ""extraversion"": 0.5,
      ""agreeableness"": 0.5,
      ""neuroticism"": 0.5,
      ""tier"": 0,
      ""hunger"": 0.5,
      ""thirst"": 0.5,
      ""energy"": 0.5
    }
  ],
  ""regions"": []
}";
            File.WriteAllText(tmp, v1Json);
            var loaded = SaveLoadService.TryLoad(tmp);
            Assert.NotNull(loaded);
            Assert.Equal(SaveLoadService.CurrentVersion, loaded!.Version);
            Assert.Single(loaded.Npcs);
            var npc = loaded.Npcs[0];
            Assert.Equal(0.5f, npc.Hunger, 3);
            Assert.Equal(0.5f, npc.Thirst, 3);
            Assert.Equal(0.5f, npc.Energy, 3);
            // New needs should default to 1
            Assert.Equal(1f, npc.Hygiene, 3);
            Assert.Equal(1f, npc.Social, 3);
            Assert.Equal(1f, npc.Safety, 3);
            Assert.Equal(1f, npc.Purpose, 3);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void InvalidNeedThresholds_Rejected()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            var json = @"{
  ""version"": 2,
  ""gameTimeSeconds"": 0,
  ""realTimeSeconds"": 0,
  ""npcs"": [
    {
      ""id"": """ + NpcId.New() + @""",
      ""givenName"": ""Test"",
      ""familyName"": ""NPC"",
      ""species"": ""Human"",
      ""height"": 1.0,
      ""build"": 1.0,
      ""palette"": ""default"",
      ""openness"": 0.5,
      ""conscientiousness"": 0.5,
      ""extraversion"": 0.5,
      ""agreeableness"": 0.5,
      ""neuroticism"": 0.5,
      ""tier"": 0,
      ""hunger"": 0.5,
      ""thirst"": 0.5,
      ""energy"": 0.5,
      ""hygiene"": 0.5,
      ""social"": 0.5,
      ""safety"": 0.5,
      ""purpose"": 0.5,
      ""criticalThreshold"": 0.5,
      ""concerningThreshold"": 0.3
    }
  ],
  ""regions"": []
}";
            File.WriteAllText(tmp, json);
            var r = SaveLoadService.TryLoad(tmp, out var status);
            Assert.Equal(LoadStatus.InvalidDocument, status);
            Assert.Null(r.Document);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void InvalidScheduleBlock_Rejected()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            var json = @"{
  ""version"": 2,
  ""gameTimeSeconds"": 0,
  ""realTimeSeconds"": 0,
  ""npcs"": [
    {
      ""id"": """ + NpcId.New() + @""",
      ""givenName"": ""Test"",
      ""familyName"": ""NPC"",
      ""species"": ""Human"",
      ""height"": 1.0,
      ""build"": 1.0,
      ""palette"": ""default"",
      ""openness"": 0.5,
      ""conscientiousness"": 0.5,
      ""extraversion"": 0.5,
      ""agreeableness"": 0.5,
      ""neuroticism"": 0.5,
      ""tier"": 0,
      ""hunger"": 0.5,
      ""thirst"": 0.5,
      ""energy"": 0.5,
      ""hygiene"": 0.5,
      ""social"": 0.5,
      ""safety"": 0.5,
      ""purpose"": 0.5,
      ""dailyRoutine"": [
        { ""activity"": ""Sleep"", ""startSecondOfDay"": -1, ""endSecondOfDay"": 1000 }
      ]
    }
  ],
  ""regions"": []
}";
            File.WriteAllText(tmp, json);
            var r = SaveLoadService.TryLoad(tmp, out var status);
            Assert.Equal(LoadStatus.InvalidDocument, status);
            Assert.Null(r.Document);
        }
        finally { File.Delete(tmp); }
    }
}
