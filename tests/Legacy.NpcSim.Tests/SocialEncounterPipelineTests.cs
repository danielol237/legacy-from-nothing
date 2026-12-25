using Legacy.NpcSim.AI;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Memory;
using Legacy.NpcSim.Social;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class SocialEncounterPipelineTests
{
    [Fact]
    public void NearbyDiscoveryAndPersonalHistoriesProduceDifferentActionsAndADeclinedApproach()
    {
        var welcoming = Npc(0, 0);
        var wary = Npc(1, 0);
        Remember(welcoming, wary, 1f, MemoryProvenance.Experienced);
        Remember(wary, welcoming, -1f, MemoryProvenance.Experienced);
        var world = WorldWith(welcoming, wary);

        world.Tick(0);

        Assert.NotNull(welcoming.CurrentSocialOpportunity);
        Assert.NotNull(wary.CurrentSocialOpportunity);
        Assert.Equal(SocialActionKind.Decline, welcoming.Ai.LastSocialAction);
        Assert.Equal(SocialActionKind.MaintainDistance, wary.Ai.LastSocialAction);
        Assert.Equal(SocialContactState.Rejected, welcoming.Ai.LastSocialContactState);
        Assert.Single(welcoming.Memories.Memories, memory => memory.Id.StartsWith("encounter-", StringComparison.Ordinal));
    }

    [Fact]
    public void DifferentHistoriesProduceDifferentActionsTowardTheSameNearbyPerson()
    {
        var welcoming = Npc(0, 0);
        var cautious = Npc(2, 0);
        var sharedPerson = Npc(1, 0);
        Remember(welcoming, sharedPerson, 1f, MemoryProvenance.Experienced, "good-history");
        Remember(cautious, sharedPerson, -1f, MemoryProvenance.Experienced, "bad-history");
        var world = WorldWith(welcoming, cautious, sharedPerson);

        world.Tick(0);

        Assert.Equal(sharedPerson.StableId, welcoming.CurrentSocialOpportunity?.TargetId);
        Assert.Equal(sharedPerson.StableId, cautious.CurrentSocialOpportunity?.TargetId);
        Assert.Equal(SocialResponse.Engage, welcoming.Ai.LastSocialDecision?.Response);
        Assert.Equal(SocialResponse.Avoid, cautious.Ai.LastSocialDecision?.Response);
        Assert.NotEqual(SocialActionKind.MaintainDistance, welcoming.Ai.LastSocialAction);
        Assert.Equal(SocialActionKind.MaintainDistance, cautious.Ai.LastSocialAction);
    }

    [Fact]
    public void CautiousNpcChangesActionAfterPositiveExperienceIsAdded()
    {
        var learner = Npc(0, 0);
        var neighbour = Npc(1, 0);
        MakeOpen(neighbour);
        Remember(learner, neighbour, -1f, MemoryProvenance.Experienced, "caution", repetitions: 1,
            emotional: 0.2f, relevance: 0.2f, consequence: 0.2f);
        var world = WorldWith(learner, neighbour);
        world.Tick(0);
        Assert.Equal(SocialActionKind.MaintainDistance, learner.Ai.LastSocialAction);

        Remember(learner, neighbour, 1f, MemoryProvenance.Experienced, "positive-reinforcement", repetitions: 12);
        world.Tick(0);

        Assert.NotEqual(SocialActionKind.MaintainDistance, learner.Ai.LastSocialAction);
        Assert.Contains(learner.Memories.Memories, memory => memory.Summary.Contains("social encounter", StringComparison.OrdinalIgnoreCase));
        Assert.True(learner.Relationships.TryGet(neighbour.StableId, out var relationship));
        Assert.True(relationship!.Familiarity > 0f);
    }

    [Fact]
    public void DirectDangerAndSecondhandRumourProduceDifferentWorldActions()
    {
        var witness = Npc(0, 0);
        var rumourHearer = Npc(100, 0);
        var witnessTarget = Npc(1, 0);
        var rumourTarget = Npc(101, 0);
        Remember(witness, witnessTarget, -1f, MemoryProvenance.Experienced);
        Remember(rumourHearer, rumourTarget, -1f, MemoryProvenance.Told, confidence: 0.5f);
        var world = WorldWith(witness, rumourHearer, witnessTarget, rumourTarget);

        world.Tick(0);

        Assert.Equal(SocialActionKind.MaintainDistance, witness.Ai.LastSocialAction);
        Assert.Equal(SocialActionKind.ObserveNearby, rumourHearer.Ai.LastSocialAction);
    }

    [Fact]
    public void EncounterCreatesDifferentPersonalExperiencesAndDirectionalRelationshipChanges()
    {
        var considerate = Npc(0, 0);
        var abrasive = Npc(1, 0);
        MakeOpen(considerate);
        MakeOpen(abrasive);
        considerate.Personality.Agreeableness = 1f;
        abrasive.Personality.Agreeableness = 0f;
        Remember(considerate, abrasive, 0.4f, MemoryProvenance.Experienced, repetitions: 8);
        Remember(abrasive, considerate, 0.4f, MemoryProvenance.Experienced, repetitions: 8);
        var world = WorldWith(considerate, abrasive);

        world.Tick(0);

        Assert.Equal(SocialActionKind.Interact, considerate.Ai.LastSocialAction);
        Assert.Equal(SocialActionKind.Interact, abrasive.Ai.LastSocialAction);
        var firstMemory = Assert.Single(considerate.Memories.Memories, memory => memory.Id.StartsWith("encounter-", StringComparison.Ordinal));
        var secondMemory = Assert.Single(abrasive.Memories.Memories, memory => memory.Id.StartsWith("encounter-", StringComparison.Ordinal));
        Assert.NotEqual(firstMemory.Valence, secondMemory.Valence);
        Assert.True(considerate.Relationships.TryGet(abrasive.StableId, out var firstView));
        Assert.True(abrasive.Relationships.TryGet(considerate.StableId, out var secondView));
        Assert.NotEqual(firstView!.Trust, secondView!.Trust);
        Assert.True(firstView.Familiarity > 0f && secondView.Familiarity > 0f);
    }

    [Fact]
    public void NegativeEncounterMemoryChangesTheNextResponse()
    {
        var first = Npc(0, 0);
        var second = Npc(1, 0);
        first.Personality.Neuroticism = 1f;
        Remember(first, second, 1f, MemoryProvenance.Experienced, "positive-history", repetitions: 1,
            emotional: 0.2f, relevance: 0.2f, consequence: 0.2f);
        Remember(second, first, -1f, MemoryProvenance.Experienced, "negative-history");
        var world = WorldWith(first, second);
        world.Tick(0);
        Assert.Equal(SocialContactState.Rejected, first.Ai.LastSocialContactState);
        Assert.Contains(first.Memories.Memories, memory => memory.Valence < -0.2f);

        world.Tick(150);

        Assert.NotEqual(SocialResponse.Engage, first.Ai.LastSocialDecision?.Response);
        Assert.NotEqual(SocialActionKind.Interact, first.Ai.LastSocialAction);
    }

    [Fact]
    public void SocialStateAndDecisionContinueAcrossSimulationTicks()
    {
        var first = Npc(0, 0);
        var second = Npc(1, 0);
        var world = WorldWith(first, second);
        world.Tick(0);
        var decision = first.Ai.LastSocialDecision;
        long actionCount = first.Ai.SocialActionCount;

        world.Tick(0);

        Assert.Same(decision, first.Ai.LastSocialDecision);
        Assert.Equal(SocialActionKind.ObserveNearby, first.Ai.LastSocialAction);
        Assert.True(first.Ai.SocialActionCount > actionCount);
    }

    private static NpcRecord Npc(float x, float y) => new(new NpcIdentity(NpcId.New()))
    {
        Position = new System.Numerics.Vector2(x, y),
        LocationId = "square"
    };

    private static void MakeOpen(NpcRecord npc)
    {
        npc.Personality.Extraversion = 1f;
        npc.Personality.Openness = 1f;
    }

    private static void Remember(
        NpcRecord owner,
        NpcRecord target,
        float valence,
        MemoryProvenance provenance,
        string id = "experience",
        int repetitions = 4,
        float emotional = 1f,
        float relevance = 1f,
        float consequence = 1f,
        float confidence = 1f)
    {
        owner.Memories.Add(new EpisodicMemory(id, id, provenance, 0, emotional, relevance, repetitions, consequence,
            situationTag: "public_encounter", targetId: target.StableId, locationId: owner.LocationId,
            valence: valence, confidence: confidence), 0);
    }

    private static World WorldWith(params NpcRecord[] npcs)
    {
        var world = new World();
        foreach (var npc in npcs) world.AddNpc(npc);
        world.RegisterSystem(new SocialEncounterSystem());
        world.RegisterSystem(new AiSystem());
        world.RegisterSystem(new SocialActionSystem());
        return world;
    }
}
