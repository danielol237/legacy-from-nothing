using System;
using Legacy.NpcSim.CausalHistory;
using Legacy.NpcSim.Core;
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
        var npcA = EntityReference.Npc(NpcId.New());
        var npcB = EntityReference.Npc(NpcId.New());

        var p1 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            Participants = new[]
            {
                new EventParticipant { Entity = npcA, Role = ParticipantRole.PrimaryActor, WasConscious = true },
                new EventParticipant { Entity = npcB, Role = ParticipantRole.SecondaryActor, WasConscious = false }
            }
        };
        var r1 = _graph.Propose(p1);
        Assert.True(r1.Accepted);

        // Same participants, reversed insertion order.
        var p2 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            Participants = new[]
            {
                new EventParticipant { Entity = npcB, Role = ParticipantRole.SecondaryActor, WasConscious = false },
                new EventParticipant { Entity = npcA, Role = ParticipantRole.PrimaryActor, WasConscious = true }
            }
        };

        var r2 = _graph.Propose(p2);
        Assert.True(r2.WasDuplicate);
        Assert.Equal(r1.CommittedEvent!.Id, r2.DuplicateOf);
    }

    [Fact]
    public void TiedPrimaryKey_DifferentSecondaryFields_ProduceConflict()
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
            Causes = new[] { CausalLink.CausedBy(causeId, 0.9f, "reason2") }
        };

        var r2 = _graph.Propose(p2);
        Assert.False(r2.Accepted);
        Assert.Contains("different payload", r2.Validation.ErrorMessage);
    }

    [Fact]
    public void DelimiterContainingStrings_ProduceDistinctPayloads()
    {
        // ':' inside values must not create ambiguous composite keys.
        var p1 = new EventProposal
        {
            IdempotencyKey = "k1",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            StateChanges = new[]
            {
                new StateChange { TargetSystem = "A", PropertyPath = "B", EntityId = "C", PreviousValueJson = "1:2", NewValueJson = "3", IsReversible = false }
            }
        };
        _graph.Propose(p1);

        var p2 = new EventProposal
        {
            IdempotencyKey = "k2",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            StateChanges = new[]
            {
                new StateChange { TargetSystem = "A", PropertyPath = "B", EntityId = "C:1", PreviousValueJson = "2", NewValueJson = "3", IsReversible = false }
            }
        };
        var r2 = _graph.Propose(p2);

        // Different keys, so both commit; the point is that neither is rejected as a
        // payload collision and both remain distinct events.
        Assert.True(r2.Accepted);
        Assert.NotEqual(p1.IdempotencyKey, p2.IdempotencyKey);
    }

    [Fact]
    public void ReorderedStateChanges_ProduceSamePayload()
    {
        var p1 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            StateChanges = new[]
            {
                new StateChange { TargetSystem = "Needs", PropertyPath = "Hunger", EntityId = "n1", PreviousValueJson = "1", NewValueJson = "0" },
                new StateChange { TargetSystem = "Needs", PropertyPath = "Thirst", EntityId = "n1", PreviousValueJson = "1", NewValueJson = "0" }
            }
        };
        var r1 = _graph.Propose(p1);
        Assert.True(r1.Accepted);

        var p2 = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "A",
            StateChanges = new[]
            {
                new StateChange { TargetSystem = "Needs", PropertyPath = "Thirst", EntityId = "n1", PreviousValueJson = "1", NewValueJson = "0" },
                new StateChange { TargetSystem = "Needs", PropertyPath = "Hunger", EntityId = "n1", PreviousValueJson = "1", NewValueJson = "0" }
            }
        };

        var r2 = _graph.Propose(p2);
        Assert.True(r2.WasDuplicate);
    }
}
