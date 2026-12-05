using System;
using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class PayloadOrderingTests
{
    private readonly Guid _worldId = Guid.NewGuid();
    private readonly CausalGraph _graph;

    public PayloadOrderingTests()
    {
        _graph = new CausalGraph(_worldId);
    }

    [Fact]
    public void ReorderedParticipants_ProduceSamePayload()
    {
        var p1 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            Participants = new[]
            {
                new EventParticipant { Entity = EntityReference.Npc(NpcId.New()), Role = ParticipantRole.PrimaryActor, WasConscious = true },
                new EventParticipant { Entity = EntityReference.Npc(NpcId.New()), Role = ParticipantRole.SecondaryActor, WasConscious = false }
            }
        };
        _graph.Propose(p1);

        var p2 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            Participants = new[]
            {
                new EventParticipant { Entity = EntityReference.Npc(NpcId.New()), Role = ParticipantRole.SecondaryActor, WasConscious = false },
                new EventParticipant { Entity = EntityReference.Npc(NpcId.New()), Role = ParticipantRole.PrimaryActor, WasConscious = true }
            }
        };

        var r2 = _graph.Propose(p2);
        // Should be Duplicate because payload is identical after ordering
        Assert.True(r2.WasDuplicate);
    }

    [Fact]
    public void TiedSortKeys_DifferentSecondaryFields_ProduceConflict()
    {
        _graph.Propose(new EventProposal { IdempotencyKey = "cause", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "Cause" });
        var causeId = EventId.Create(_worldId, 0);

        var p1 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 2000,
            Summary = "A",
            Causes = new[] { CausalLink.CausedBy(causeId, 0.9f, "reason1") }
        };
        _graph.Propose(p1);

        var p2 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 2000,
            Summary = "A",
            Causes = new[] { CausalLink.CausedBy(causeId, 0.9f, "reason2") } // Different reasoning
        };

        var r2 = _graph.Propose(p2);
        Assert.False(r2.Accepted);
        Assert.Contains("different payload", r2.Validation.ErrorMessage);
    }
}
