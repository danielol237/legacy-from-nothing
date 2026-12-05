using System;
using Legacy.NpcSim.CausalHistory;
using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class PayloadComparisonTests
{
    private readonly Guid _worldId = Guid.NewGuid();
    private readonly CausalGraph _graph;

    public PayloadComparisonTests()
    {
        _graph = new CausalGraph(_worldId);
    }

    [Fact]
    public void SameKeySamePayload_ReturnsDuplicate()
    {
        var p = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            Participants = new[] { new EventParticipant { Entity = EntityReference.Npc(NpcId.New()), Role = ParticipantRole.PrimaryActor, WasConscious = true } }
        };

        var r1 = _graph.Propose(p);
        var r2 = _graph.Propose(p);

        Assert.True(r2.WasDuplicate);
    }

    [Fact]
    public void SameKeyDifferentParticipants_ReturnsConflict()
    {
        var p1 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            Participants = new[] { new EventParticipant { Entity = EntityReference.Npc(NpcId.New()), Role = ParticipantRole.PrimaryActor, WasConscious = true } }
        };
        _graph.Propose(p1);

        var p2 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            Participants = new[] { new EventParticipant { Entity = EntityReference.Npc(NpcId.New()), Role = ParticipantRole.SecondaryActor, WasConscious = false } }
        };

        var r2 = _graph.Propose(p2);
        Assert.False(r2.Accepted);
        Assert.Contains("different payload", r2.Validation.ErrorMessage);
    }

    [Fact]
    public void SameKeyDifferentLinks_ReturnsConflict()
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
            Causes = new[] { CausalLink.CausedBy(causeId, 0.9f) }
        };
        _graph.Propose(p1);

        var p2 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 2000,
            Summary = "A",
            Causes = new[] { CausalLink.CausedBy(causeId, 0.5f) } // Different confidence
        };

        var r2 = _graph.Propose(p2);
        Assert.False(r2.Accepted);
        Assert.Contains("different payload", r2.Validation.ErrorMessage);
    }

    [Fact]
    public void SameKeyDifferentStateChanges_ReturnsConflict()
    {
        var p1 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            StateChanges = new[] { new StateChange { TargetSystem = "Needs", PropertyPath = "Hunger", EntityId = "npc1", PreviousValueJson = "1", NewValueJson = "0" } }
        };
        _graph.Propose(p1);

        var p2 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            StateChanges = new[] { new StateChange { TargetSystem = "Needs", PropertyPath = "Hunger", EntityId = "npc1", PreviousValueJson = "1", NewValueJson = "0.5" } }
        };

        var r2 = _graph.Propose(p2);
        Assert.False(r2.Accepted);
        Assert.Contains("different payload", r2.Validation.ErrorMessage);
    }
}
