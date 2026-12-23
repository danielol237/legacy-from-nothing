using Legacy.NpcSim.AI;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Memory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class MemoryDrivenDecisionTests
{
    private static readonly SocialDecisionContext Meeting = new("community_meeting", "npc-b", "market-square");

    [Fact]
    public void ComparableNpcsRespondDifferentlyWhenOneRemembersBetrayal()
    {
        var open = NewNpc("open");
        var wary = NewNpc("wary");
        AddMemory(open, "reliable-friend", MemoryProvenance.Experienced, 1f, 0, target: "npc-b", situation: "community_meeting");
        AddMemory(wary, "betrayal", MemoryProvenance.Experienced, -1f, 0, target: "npc-b", situation: "community_meeting");

        Assert.Equal(SocialResponse.Engage, MemoryAwareSocialDecision.Decide(open.Memories, open.Personality, Meeting, 0).Response);
        Assert.Equal(SocialResponse.Avoid, MemoryAwareSocialDecision.Decide(wary.Memories, wary.Personality, Meeting, 0).Response);
    }

    [Fact]
    public void NewPositiveExperienceChangesLaterResponse()
    {
        var npc = NewNpc("learner");
        Assert.Equal(SocialResponse.Observe, MemoryAwareSocialDecision.Decide(npc.Memories, npc.Personality, Meeting, 0).Response);

        AddMemory(npc, "helped", MemoryProvenance.Experienced, 1f, 1, target: "npc-b", situation: "community_meeting");

        Assert.Equal(SocialResponse.Engage, MemoryAwareSocialDecision.Decide(npc.Memories, npc.Personality, Meeting, 1).Response);
        Assert.Equal(EpistemicStatus.KnownExperience, MemoryAwareSocialDecision.Decide(npc.Memories, npc.Personality, Meeting, 1).StrongestEvidenceStatus);
    }

    [Fact]
    public void DirectDangerOutweighsSecondhandRumour()
    {
        var direct = NewNpc("direct");
        var rumour = NewNpc("rumour");
        AddMemory(direct, "danger", MemoryProvenance.Experienced, -1f, 0, location: "market-square", confidence: 1f);
        AddMemory(rumour, "story", MemoryProvenance.Told, -1f, 0, location: "market-square", confidence: 0.5f);

        var directDecision = MemoryAwareSocialDecision.Decide(direct.Memories, direct.Personality, Meeting, 0);
        var rumourDecision = MemoryAwareSocialDecision.Decide(rumour.Memories, rumour.Personality, Meeting, 0);

        Assert.Equal(SocialResponse.Avoid, directDecision.Response);
        Assert.Equal(SocialResponse.Observe, rumourDecision.Response);
        Assert.Equal(EpistemicStatus.KnownExperience, directDecision.StrongestEvidenceStatus);
        Assert.Equal(EpistemicStatus.Suspected, rumourDecision.StrongestEvidenceStatus);
        Assert.True(directDecision.Confidence > rumourDecision.Confidence);
    }

    [Fact]
    public void SameEncounterCanProduceDifferentPerspectives()
    {
        var grateful = NewNpc("grateful");
        var resentful = NewNpc("resentful");
        AddMemory(grateful, "shared-positive", MemoryProvenance.Experienced, 1f, 0, target: "npc-b", situation: "community_meeting");
        AddMemory(resentful, "shared-negative", MemoryProvenance.Experienced, -1f, 0, target: "npc-b", situation: "community_meeting");

        Assert.Equal(SocialResponse.Engage, MemoryAwareSocialDecision.Decide(grateful.Memories, grateful.Personality, Meeting, 0).Response);
        Assert.Equal(SocialResponse.Avoid, MemoryAwareSocialDecision.Decide(resentful.Memories, resentful.Personality, Meeting, 0).Response);
    }

    [Fact]
    public void PersonalityAndUncertainExperienceInteractWithoutFlatteningEveryoneToSameChoice()
    {
        var outgoing = NewNpc("outgoing");
        var reserved = NewNpc("reserved");
        outgoing.Personality.Extraversion = 1f;
        outgoing.Personality.Agreeableness = 1f;
        outgoing.Personality.Openness = 1f;
        reserved.Personality.Extraversion = 0f;
        reserved.Personality.Agreeableness = 0f;
        reserved.Personality.Openness = 0f;
        AddMemory(outgoing, "uncertain-invitation", MemoryProvenance.Told, 1f, 0,
            target: "npc-b", situation: "community_meeting", confidence: 0.5f);
        AddMemory(reserved, "uncertain-invitation", MemoryProvenance.Told, 1f, 0,
            target: "npc-b", situation: "community_meeting", confidence: 0.5f);

        var outgoingResponse = MemoryAwareSocialDecision.Decide(outgoing.Memories, outgoing.Personality, Meeting, 0).Response;
        var reservedResponse = MemoryAwareSocialDecision.Decide(reserved.Memories, reserved.Personality, Meeting, 0).Response;

        Assert.Equal(SocialResponse.Engage, outgoingResponse);
        Assert.Equal(SocialResponse.Observe, reservedResponse);
    }

    [Fact]
    public void UnrelatedMemoryDoesNotBiasCurrentOpportunity()
    {
        var npc = NewNpc("specific");
        AddMemory(npc, "different-person", MemoryProvenance.Experienced, -1f, 0,
            target: "npc-c", situation: "private_argument", location: "old-station");

        var decision = MemoryAwareSocialDecision.Decide(npc.Memories, npc.Personality, Meeting, 0);

        Assert.Equal(SocialResponse.Observe, decision.Response);
        Assert.Empty(decision.SupportingMemoryIds);
        Assert.Equal(0f, decision.EvidenceStrength);
    }

    [Fact]
    public void DecayedExperienceLosesInfluence()
    {
        var npc = NewNpc("time");
        AddMemory(npc, "old-danger", MemoryProvenance.Experienced, -1f, 0, location: "market-square");

        var recent = MemoryAwareSocialDecision.Decide(npc.Memories, npc.Personality, Meeting, 0);
        var aged = MemoryAwareSocialDecision.Decide(npc.Memories, npc.Personality, Meeting, 12096);

        Assert.Equal(SocialResponse.Avoid, recent.Response);
        Assert.Equal(SocialResponse.Observe, aged.Response);
        Assert.True(aged.EvidenceStrength < recent.EvidenceStrength);
    }

    [Fact]
    public void AiSystemRetainsResponseAcrossTicksAndRefreshesOnNewExperience()
    {
        var npc = NewNpc("persistent");
        npc.CurrentSocialOpportunity = Meeting;
        var world = new World();
        world.AddNpc(npc);
        world.RegisterSystem(new AiSystem());

        world.Tick(0);
        var first = Assert.IsType<SocialDecision>(npc.Ai.LastSocialDecision);
        world.Tick(0);
        Assert.Same(first, npc.Ai.LastSocialDecision);

        AddMemory(npc, "new-experience", MemoryProvenance.Experienced, -1f, 0, target: "npc-b", situation: "community_meeting");
        world.Tick(0);

        Assert.Equal(SocialResponse.Avoid, npc.Ai.LastSocialDecision?.Response);
    }

    private static NpcRecord NewNpc(string id) => new(new NpcIdentity(new NpcId(Guid.NewGuid())));

    private static void AddMemory(
        NpcRecord npc,
        string id,
        MemoryProvenance provenance,
        float valence,
        double occurredAt,
        string? target = null,
        string? location = null,
        string situation = "",
        float confidence = 1f)
    {
        npc.Memories.Add(new EpisodicMemory(id, id, provenance, occurredAt, 1f, 1f, 4, 1f,
            situationTag: situation, targetId: target, locationId: location, valence: valence, confidence: confidence), occurredAt);
    }
}
