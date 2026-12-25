using System.Numerics;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Memory;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Persistence;
using Legacy.NpcSim.Social;
using Xunit;

namespace Legacy.NpcSim.Tests;

public sealed class SocialHardeningTests
{
    [Fact]
    public void MovementUsesRealSecondsAndIsConsistentAcrossTickPartitions()
    {
        var coarse = MovementWorld();
        var fine = MovementWorld();
        coarse.Tick(0.5);
        for (int i = 0; i < 10; i++) fine.Tick(0.05);
        Assert.Equal(coarse.Npcs[0].Position.X, fine.Npcs[0].Position.X, 4);
        Assert.InRange(coarse.Npcs[0].Position.X, 0.49f, 0.51f);
    }

    [Fact]
    public void LargeElapsedInputBoundsVisibleCatchUpWithoutChangingWorldClock()
    {
        var world = MovementWorld(100f);
        world.Tick(100);
        Assert.Equal(2400d, world.Clock.GameTimeSeconds);
        Assert.InRange(world.Npcs[0].Position.X, 0.79f, 0.81f);
    }

    [Fact]
    public void OfflineAdvanceMovesWorldTimeButDoesNotReplayVisibleSocialMovement()
    {
        var world = MovementWorld(100f);
        world.RegisterSystem(new NeedSystem());
        world.AdvanceOffline(3600d);
        Assert.Equal(86400d, world.Clock.GameTimeSeconds);
        Assert.Equal(0f, world.Npcs[0].Position.X);
        Assert.Equal(0f, world.Npcs[0].Needs.Get(NeedType.Hunger).Value);
        Assert.False(world.IsOfflineAdvance);
    }

    [Fact]
    public void DiscoveryRetainsSeveralCandidatesAndPrefersKnownPersonOverCloserStranger()
    {
        var chooser = Npc(0);
        var closeStranger = Npc(1);
        var familiarPerson = Npc(12);
        Remember(chooser, familiarPerson, 1f, MemoryProvenance.Experienced, "familiar");
        var world = WorldWith(chooser, closeStranger, familiarPerson);
        world.Tick(0);
        Assert.Equal(2, chooser.SocialOpportunities.Count);
        Assert.Equal(familiarPerson.StableId, chooser.CurrentSocialOpportunity?.TargetId);
    }

    [Fact]
    public void IntrovertedSatisfiedNpcCanPreferSolitude()
    {
        var npc = Npc(0);
        npc.Personality.Extraversion = 0.1f;
        npc.Needs.Get(NeedType.Social).Value = 0.9f;
        var world = WorldWith(npc, Npc(1));
        world.Tick(0);
        Assert.Null(npc.CurrentSocialOpportunity);
        Assert.Empty(npc.SocialOpportunities);
    }

    [Fact]
    public void SpatialHashDropsCellsThatNoLongerContainNpcs()
    {
        var npc = Npc(0);
        var system = new SocialEncounterSystem();
        var world = new World(); world.AddNpc(npc); world.RegisterSystem(system);
        world.Tick(0);
        for (int i = 1; i <= 20; i++) { npc.Position = new Vector2(i * 100f, 0f); world.Tick(5); }
        Assert.Equal(1, system.RetainedCellCount);
    }

    [Fact]
    public void OneSidedInitiationGetsIndependentHesitantResponseAndIndividualExperiences()
    {
        var initiator = Npc(0);
        var receiver = Npc(1);
        Remember(initiator, receiver, 1f, MemoryProvenance.Experienced, "welcome");
        var world = WorldWith(initiator, receiver);
        world.Tick(0);
        Assert.Equal(SocialContactState.Hesitated, initiator.Ai.LastSocialContactState);
        Assert.Equal(SocialActionKind.Interact, initiator.Ai.LastSocialAction);
        Assert.Equal(SocialActionKind.ObserveNearby, receiver.Ai.LastSocialAction);
        var first = Assert.Single(initiator.Memories.Memories, m => m.Id.StartsWith("encounter-", StringComparison.Ordinal));
        var second = Assert.Single(receiver.Memories.Memories, m => m.Id.StartsWith("encounter-", StringComparison.Ordinal));
        Assert.NotEqual(first.Valence, second.Valence);
    }

    [Fact]
    public void AcceptedAndRejectedContactMoveTrustAndResentmentInOppositeDirections()
    {
        var acceptedA = Npc(0); var acceptedB = Npc(1);
        Remember(acceptedA, acceptedB, 1f, MemoryProvenance.Experienced, "positive");
        Remember(acceptedB, acceptedA, 1f, MemoryProvenance.Experienced, "positive");
        var acceptedWorld = WorldWith(acceptedA, acceptedB);
        acceptedWorld.Tick(0);

        var rejectedA = Npc(0); var rejectedB = Npc(1);
        Remember(rejectedA, rejectedB, 1f, MemoryProvenance.Experienced, "positive");
        Remember(rejectedB, rejectedA, -1f, MemoryProvenance.Experienced, "negative");
        var rejectedWorld = WorldWith(rejectedA, rejectedB);
        rejectedWorld.Tick(0);

        Assert.True(acceptedA.Relationships.TryGet(acceptedB.StableId, out var positive));
        Assert.True(rejectedA.Relationships.TryGet(rejectedB.StableId, out var negative));
        Assert.True(positive!.Trust > 0.5f);
        Assert.True(negative!.Trust < 0.5f && negative.Resentment > 0f);
    }

    [Fact]
    public void RelationshipDimensionsRespondToDifferentSignalsIndependently()
    {
        var owner = Npc(0); var other = Npc(1);
        var relationship = owner.Relationships.GetOrCreate(other.StableId);
        relationship.ApplyInteraction(0f, 1f, 0.8f, 1d, other);
        Assert.Equal(0.5f, relationship.Trust);
        Assert.Equal(0f, relationship.Affection);
        Assert.True(relationship.Respect > 0.5f);
        Assert.True(relationship.Dependence > 0f);
        Assert.Equal(0f, relationship.Rivalry);
    }

    [Fact]
    public void AcceptedSupportCreatesDependenceWhereAOrdinaryGreetingDoesNot()
    {
        var helper = Npc(0); var recipient = Npc(1);
        helper.Personality.Extraversion = 1f; helper.Personality.Openness = 1f;
        recipient.Personality.Extraversion = 1f; recipient.Personality.Openness = 1f;
        recipient.Needs.Get(NeedType.Purpose).Value = 0.2f;
        Remember(helper, recipient, 1f, MemoryProvenance.Experienced, "positive");
        Remember(recipient, helper, 1f, MemoryProvenance.Experienced, "positive");
        var world = WorldWith(helper, recipient);
        world.Tick(0);
        Assert.True(recipient.Relationships.TryGet(helper.StableId, out var supportedRelationship));
        Assert.True(supportedRelationship!.Dependence > 0f);

        var greeter = Npc(0); var greeted = Npc(1);
        greeter.Personality.Extraversion = 1f; greeter.Personality.Openness = 1f;
        greeted.Personality.Extraversion = 1f; greeted.Personality.Openness = 1f;
        Remember(greeter, greeted, 1f, MemoryProvenance.Experienced, "positive");
        Remember(greeted, greeter, 1f, MemoryProvenance.Experienced, "positive");
        WorldWith(greeter, greeted).Tick(0);
        Assert.True(greeted.Relationships.TryGet(greeter.StableId, out var greetedRelationship));
        Assert.Equal(0f, greetedRelationship!.Dependence);
    }

    [Fact]
    public void SaveLoadPreservesIdentityMemoryRelationshipsHabitsAndSocialState()
    {
        var first = Npc(0); var second = Npc(1);
        first.Identity.GivenName = "Mara";
        first.Ai.LastSocialContactState = SocialContactState.Hesitated;
        first.Ai.SocialActionCount = 9;
        first.Ai.LastSocialIntent = SocialIntent.Greeting;
        first.Ai.LastSocialOutcome = SocialOutcomeKind.BriefAcknowledgement;
        first.SocialInteractionReadyAtSimHours = 7.5d;
        first.CurrentActivity = "walking";
        Remember(first, second, -0.4f, MemoryProvenance.Told, "rumour", confidence: 0.45f);
        first.Relationships.GetOrCreate(second.StableId).Restore(0.72f, 0.35f, 0.2f, 0.8f,
            0.1f, 0.55f, 0.25f, 0.05f, 1d, 4);
        first.Habits.Restore("social-visit", "square", 0.6f, 4, 1d);
        var world = WorldWith(first, second);
        world.Clock.SetTime(3600d);
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            SaveLoadService.Save(path, new SaveLoadOrchestrator(world).BuildSnapshot());
            var loaded = Assert.IsType<SaveDocument>(SaveLoadService.TryLoad(path));
            var reconstructed = new World();
            reconstructed.AddNpc(Npc(50));
            new SaveLoadOrchestrator(reconstructed).ApplySnapshot(loaded);
            Assert.Equal(2, reconstructed.Npcs.Count);
            var restored = Assert.Single(reconstructed.Npcs, n => n.StableId == first.StableId);
            Assert.Equal(86400d, reconstructed.Clock.GameTimeSeconds);
            Assert.Equal("Mara", restored.Identity.GivenName);
            Assert.Equal("walking", restored.CurrentActivity);
            Assert.Equal(7.5d, restored.SocialInteractionReadyAtSimHours);
            Assert.Equal(SocialContactState.Hesitated, restored.Ai.LastSocialContactState);
            Assert.Equal(9, restored.Ai.SocialActionCount);
            Assert.Equal(SocialOutcomeKind.BriefAcknowledgement, restored.Ai.LastSocialOutcome);
            var memory = Assert.Single(restored.Memories.Memories);
            Assert.Equal(MemoryProvenance.Told, memory.Provenance);
            Assert.Equal(0.45f, memory.Confidence);
            Assert.True(restored.Relationships.TryGet(second.StableId, out var relation));
            Assert.Equal(0.72f, relation!.Trust);
            Assert.Equal(0.25f, relation.Dependence);
            Assert.Equal(0.6f, restored.Habits.GetStrength("social-visit", "square", 1d));
            world.Tick(0);
            reconstructed.RegisterSystem(new SocialEncounterSystem());
            reconstructed.RegisterSystem(new AiSystem());
            reconstructed.RegisterSystem(new SocialActionSystem());
            reconstructed.Tick(0);
            Assert.Equal(first.Ai.LastSocialDecision?.Response, restored.Ai.LastSocialDecision?.Response);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public void SaveValidationRejectsMissingRelationshipReferencesAndDuplicateIdentities()
    {
        var world = WorldWith(Npc(0));
        var doc = new SaveLoadOrchestrator(world).BuildSnapshot();
        doc.Npcs[0].Relationships.Add(new SavedRelationship { TargetId = NpcId.New().ToString() });
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            SaveLoadService.Save(path, doc);
            Assert.Equal(LoadStatus.InvalidDocument, SaveLoadService.TryLoad(path, out _).Status);
            doc.Npcs.Clear();
            var duplicate = new SavedNpc { Id = world.Npcs[0].StableId };
            doc.Npcs.Add(duplicate); doc.Npcs.Add(new SavedNpc { Id = duplicate.Id });
            SaveLoadService.Save(path, doc);
            Assert.Equal(LoadStatus.InvalidDocument, SaveLoadService.TryLoad(path, out _).Status);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public void VersionThreeSaveMigratesToCurrentVersionWithoutInventingHistory()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(path, "{\"Version\":3,\"RealTimeSeconds\":0,\"GameTimeSeconds\":0,\"Npcs\":[],\"Regions\":[]}");
            var result = SaveLoadService.TryLoad(path, out _);
            Assert.True(result.IsSuccess);
            Assert.Equal(SaveLoadService.CurrentVersion, result.Document!.Version);
            Assert.Empty(result.Document.Npcs);
        }
        finally { if (File.Exists(path)) File.Delete(path); if (File.Exists(path + ".bak")) File.Delete(path + ".bak"); }
    }

    [Fact]
    public void RepeatedRewardStrengthensHabitAndChangedExperienceWeakensIt()
    {
        var habits = new Legacy.NpcSim.Habits.HabitStore();
        habits.Observe("visit", "library", 0.8f, 1d);
        float initial = habits.GetStrength("visit", "library", 1d);
        habits.Observe("visit", "library", 0.8f, 2d);
        float reinforced = habits.GetStrength("visit", "library", 2d);
        habits.Observe("visit", "library", -1f, 3d);
        float weakened = habits.GetStrength("visit", "library", 3d);
        Assert.True(reinforced > initial);
        Assert.True(weakened < reinforced);
    }

    [Fact]
    public void HabitStrengthDecaysWhenItsContextStopsBeingReinforced()
    {
        var habits = new Legacy.NpcSim.Habits.HabitStore();
        habits.Observe("visit", "library", 1f, 0d);
        float current = habits.GetStrength("visit", "library", 0d);
        Assert.True(habits.GetStrength("visit", "library", 24d * 30d) < current);
    }

    private static World MovementWorld(float targetX = 12f)
    {
        var mover = Npc(0); var target = Npc(targetX);
        Remember(mover, target, 1f, MemoryProvenance.Experienced, "positive");
        return WorldWith(mover, target);
    }

    private static NpcRecord Npc(float x) => new(new NpcIdentity(NpcId.New()))
    { Position = new Vector2(x, 0f), LocationId = "square" };

    private static void Remember(NpcRecord owner, NpcRecord target, float valence, MemoryProvenance provenance,
        string id, float confidence = 1f) => owner.Memories.Add(new EpisodicMemory(id, id, provenance, 0d,
            1f, 1f, 8, 0.8f, situationTag: "public_encounter", targetId: target.StableId,
            locationId: owner.LocationId, valence: valence, confidence: confidence), 0d);

    private static World WorldWith(params NpcRecord[] npcs)
    {
        var world = new World(); foreach (var npc in npcs) world.AddNpc(npc);
        world.RegisterSystem(new SocialEncounterSystem()); world.RegisterSystem(new AiSystem());
        world.RegisterSystem(new SocialActionSystem()); return world;
    }
}
