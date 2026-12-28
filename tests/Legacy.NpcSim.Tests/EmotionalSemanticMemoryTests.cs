using System.Numerics;
using Legacy.NpcSim.AI;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Memory;
using Legacy.NpcSim.Persistence;
using Xunit;

namespace Legacy.NpcSim.Tests;

public sealed class EmotionalSemanticMemoryTests
{
    [Fact]
    public void EmotionalTraceDecaysBySimulationTimeAndCanBeRetriggered()
    {
        var store = new EmotionalMemoryStore();
        store.AddOrUpdate(new EmotionalTrace("fear:bridge", EmotionType.Fear, .8f, -1f, 0d, 168d,
            subjectId: "bridge"), 0d);
        Assert.InRange(store.Traces[0].CurrentIntensity(168d), .39f, .41f);
        Assert.True(store.GetAppraisal("bridge", null, null, 168d) < 0f);
        Assert.Equal(1, store.Retrigger("bridge", null, null, 168d, .5f));
        Assert.True(store.Traces[0].CurrentIntensity(168d) > .4f);
    }

    [Fact]
    public void EmotionalTracesAreIndividualAndProtectedFromCapacityEviction()
    {
        var store = new EmotionalMemoryStore(1);
        store.AddOrUpdate(new EmotionalTrace("important", EmotionType.Grief, .9f, -1f, 0d, protectedFromCapacityEviction: true), 0d);
        store.AddOrUpdate(new EmotionalTrace("minor", EmotionType.Affection, .1f, 1f, 0d), 0d);
        Assert.Single(store.Traces);
        Assert.Equal("important", store.Traces[0].Id);

        var other = new EmotionalMemoryStore();
        other.AddOrUpdate(new EmotionalTrace("same-event", EmotionType.Trust, .2f, 1f, 0d), 0d);
        Assert.NotEqual(store.Traces[0].Intensity, other.Traces[0].Intensity);
    }

    [Fact]
    public void SemanticBeliefPreservesProvenanceAndContradictionWeakensConfidence()
    {
        var store = new SemanticMemoryStore();
        var belief = store.ObserveEvidence("is trustworthy", "npc-b", "public", 1f, true, 1f,
            MemoryProvenance.Told, "rumour-1", 0d);
        float before = belief.Confidence;
        store.ObserveEvidence("is trustworthy", "npc-b", "public", 1f, true, .8f,
            MemoryProvenance.Told, "rumour-2", 1d);
        Assert.Equal(MemoryProvenance.Told, belief.Provenance);
        Assert.True(belief.Confidence > before);
        store.ObserveEvidence("is trustworthy", "npc-b", "public", 1f, false, 1f,
            MemoryProvenance.Experienced, "direct-contradiction", 2d);
        Assert.True(belief.Confidence < 1f);
        Assert.Equal(1, belief.ContradictingEvidenceCount);
        Assert.Equal(MemoryProvenance.Experienced, belief.Provenance);
    }

    [Fact]
    public void RepeatedRumoursStrengthenConfidenceWithoutBecomingExperienced()
    {
        var store = new SemanticMemoryStore();
        var belief = store.ObserveEvidence("is dangerous", "place-a", "travel", 1f, true, .5f,
            MemoryProvenance.Told, "rumour-1", 0d);
        store.ObserveEvidence("is dangerous", "place-a", "travel", 1f, true, .5f,
            MemoryProvenance.Told, "rumour-2", 1d);
        store.ObserveEvidence("is dangerous", "place-a", "travel", 1f, true, .5f,
            MemoryProvenance.Told, "rumour-3", 2d);
        Assert.Equal(MemoryProvenance.Told, belief.Provenance);
        Assert.Equal(3, belief.SupportingEvidenceCount);
        Assert.Equal(0, belief.ContradictingEvidenceCount);
    }

    [Fact]
    public void ConsolidationCreatesEmotionalAndSemanticLayersFromSalientEpisodes()
    {
        var owner = Npc();
        var target = Npc();
        owner.Memories.Add(new EpisodicMemory("episode-1", "bad encounter", MemoryProvenance.Experienced, 0d,
            .9f, .9f, 2, .8f, situationTag: "public_encounter", targetId: target.StableId,
            locationId: "square", valence: -1f), 0d);
        var world = new World(); world.AddNpc(owner); world.AddNpc(target);
        var consolidation = new MemoryConsolidationSystem();
        world.RegisterSystem(consolidation);
        consolidation.Update(world, 0d);
        Assert.NotEmpty(owner.EmotionalMemories.Traces);
        Assert.NotEmpty(owner.SemanticMemories.Beliefs);
        Assert.Contains(owner.SemanticMemories.Beliefs, b => b.Provenance == MemoryProvenance.Experienced);
    }

    [Fact]
    public void ConsolidationIsDeterministicThroughOfflineProgression()
    {
        var a = Npc(); var b = Npc();
        var memory = new EpisodicMemory("same", "good place", MemoryProvenance.Told, 0d, .8f, .8f, 3, .5f,
            situationTag: "visit", locationId: "market", valence: 1f);
        a.Memories.Add(memory, 0d); b.Memories.Add(new EpisodicMemory("same", "good place", MemoryProvenance.Told, 0d, .8f, .8f, 3, .5f,
            situationTag: "visit", locationId: "market", valence: 1f), 0d);
        var first = new World(); first.AddNpc(a); first.RegisterSystem(new MemoryConsolidationSystem());
        var second = new World(); second.AddNpc(b); second.RegisterSystem(new MemoryConsolidationSystem());
        first.AdvanceOffline(3600d); second.AdvanceOffline(3600d);
        Assert.Equal(a.EmotionalMemories.GetAppraisal(null, "market", null, 24d), b.EmotionalMemories.GetAppraisal(null, "market", null, 24d));
        Assert.Equal(a.SemanticMemories.Beliefs.Single().Confidence, b.SemanticMemories.Beliefs.Single().Confidence, 4);
    }

    [Fact]
    public void SaveLoadRoundTripPreservesEmotionalAndSemanticMemory()
    {
        var npc = Npc();
        npc.EmotionalMemories.AddOrUpdate(new EmotionalTrace("trust:x", EmotionType.Trust, .7f, 1f, 0d,
            locationId: "social"), 0d);
        npc.SemanticMemories.ObserveEvidence("is trustworthy", null, "social", 1f,
            true, .8f, MemoryProvenance.Experienced, "evidence", 0d);
        var world = new World(); world.AddNpc(npc);
        var doc = new SaveLoadOrchestrator(world).BuildSnapshot();
        Assert.Equal(5, doc.Version);
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            SaveLoadService.Save(path, doc);
            var loaded = Assert.IsType<SaveDocument>(SaveLoadService.TryLoad(path));
            Assert.Single(loaded.Npcs[0].EmotionalMemories);
            Assert.Single(loaded.Npcs[0].SemanticBeliefs);
            Assert.Equal(MemoryProvenance.Experienced, (MemoryProvenance)loaded.Npcs[0].SemanticBeliefs[0].Provenance);
        }
        finally { if (File.Exists(path)) File.Delete(path); if (File.Exists(path + ".bak")) File.Delete(path + ".bak"); }
    }

    [Fact]
    public void SaveValidationRejectsMalformedEmotionalAndSemanticMemory()
    {
        var world = new World(); world.AddNpc(Npc());
        var doc = new SaveLoadOrchestrator(world).BuildSnapshot();
        doc.Npcs[0].EmotionalMemories.Add(new SavedEmotionalTrace { Id = "bad", Emotion = 99, Intensity = 0.5f });
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            SaveLoadService.Save(path, doc);
            Assert.Equal(LoadStatus.InvalidDocument, SaveLoadService.TryLoad(path, out _).Status);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    private static NpcRecord Npc() => new(new NpcIdentity(NpcId.New())) { LocationId = "square", Position = Vector2.Zero };
}
