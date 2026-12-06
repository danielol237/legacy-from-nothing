using Legacy.NpcSim.CausalHistory;
using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class CausalGraphTests
{
    private readonly Guid _worldId = Guid.NewGuid();
    private readonly CausalGraph _graph;

    public CausalGraphTests()
    {
        _graph = new CausalGraph(_worldId);
    }

    [Fact]
    public void Propose_ValidProposal_ReturnsAcceptedWithEvent()
    {
        var proposal = new EventProposal
        {
            IdempotencyKey = "test:1",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000.0,
            Summary = "Test event",
            Participants = new[]
            {
                new EventParticipant
                {
                    Entity = EntityReference.Npc(NpcId.New()),
                    Role = ParticipantRole.PrimaryActor,
                    WasConscious = true
                }
            }
        };

        var result = _graph.Propose(proposal);

        Assert.True(result.Accepted);
        Assert.NotNull(result.CommittedEvent);
        Assert.Equal(EventSignificance.Notable, result.CommittedEvent!.Significance);
        Assert.Equal(EventCategory.Social, result.CommittedEvent.Category);
        Assert.Equal(1000.0, result.CommittedEvent.GameTimeSeconds);
        Assert.Equal("Test event", result.CommittedEvent.Summary);
        Assert.True(result.CommittedEvent.Id.IsValid);
        Assert.Equal(_worldId, result.CommittedEvent.Id.WorldId);
        Assert.Equal(0, result.CommittedEvent.Id.Sequence);
    }

    [Fact]
    public void Propose_DuplicateIdempotencyKey_ReturnsDuplicate()
    {
        var proposal = new EventProposal
        {
            IdempotencyKey = "test:duplicate",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000.0,
            Summary = "First"
        };

        var result1 = _graph.Propose(proposal);
        Assert.True(result1.Accepted);

        // Same idempotency key, same content -> Duplicate
        var result2 = _graph.Propose(proposal);
        Assert.True(result2.Accepted);
        Assert.True(result2.WasDuplicate);
        Assert.Equal(result1.CommittedEvent!.Id, result2.DuplicateOf);

        // Same idempotency key, different content -> Conflict
        var proposal2 = new EventProposal
        {
            IdempotencyKey = "test:duplicate",
            Significance = EventSignificance.Significant,
            Category = EventCategory.Economic,
            GameTimeSeconds = 2000.0,
            Summary = "Second"
        };

        var result3 = _graph.Propose(proposal2);
        Assert.False(result3.Accepted);
        Assert.False(result3.WasDuplicate);
        Assert.Contains("different payload", result3.Validation.ErrorMessage);
    }

    [Fact]
    public void Propose_MissingIdempotencyKey_Rejected()
    {
        var proposal = new EventProposal
        {
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000.0,
            Summary = "No key"
        };

        var result = _graph.Propose(proposal);

        Assert.False(result.Accepted);
        Assert.False(result.Validation.IsValid);
        Assert.Contains("IdempotencyKey", result.Validation.ErrorMessage);
    }

    [Fact]
    public void Propose_CausalLinkToFutureEvent_Rejected()
    {
        // First, create a cause event at time 2000
        var causeProposal = new EventProposal
        {
            IdempotencyKey = "cause",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 2000.0,
            Summary = "Cause event"
        };
        _graph.Propose(causeProposal);

        // Now propose an effect at time 1000 that references the future cause
        var effectProposal = new EventProposal
        {
            IdempotencyKey = "effect",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000.0,
            Summary = "Effect before cause",
            Causes = new[]
            {
                CausalLink.CausedBy(EventId.Create(_worldId, 0))
            }
        };

        var result = _graph.Propose(effectProposal);

        Assert.False(result.Accepted);
        Assert.Contains("occurs after", result.Validation.ErrorMessage);
    }

    [Fact]
    public void Propose_SimultaneousCauseWithHigherSequence_Rejected()
    {
        // Create first event at time 1000, sequence 0
        var first = new EventProposal
        {
            IdempotencyKey = "first",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000.0,
            Summary = "First"
        };
        _graph.Propose(first);

        // Propose second event at same time, referencing first as cause
        // This should work because first has sequence 0, second will have sequence 1
        var second = new EventProposal
        {
            IdempotencyKey = "second",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000.0,
            Summary = "Second",
            Causes = new[]
            {
                CausalLink.CausedBy(EventId.Create(_worldId, 0))
            }
        };
        var result = _graph.Propose(second);
        Assert.True(result.Accepted);
    }

    [Fact]
    public void GetCauses_ReturnsCorrectLinks()
    {
        var cause = new EventProposal
        {
            IdempotencyKey = "cause",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000.0,
            Summary = "Cause"
        };
        _graph.Propose(cause);

        var effect = new EventProposal
        {
            IdempotencyKey = "effect",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 2000.0,
            Summary = "Effect",
            Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 0)) }
        };
        _graph.Propose(effect);

        var effectId = EventId.Create(_worldId, 1);
        var causes = _graph.GetCauses(effectId);

        Assert.Single(causes);
        Assert.Equal(CausalLinkType.CausedBy, causes[0].Type);
        Assert.Equal(EventId.Create(_worldId, 0), causes[0].TargetEventId);
    }

    [Fact]
    public void GetEffects_ReturnsCorrectLinks()
    {
        var cause = new EventProposal
        {
            IdempotencyKey = "cause",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000.0,
            Summary = "Cause"
        };
        _graph.Propose(cause);

        var effect = new EventProposal
        {
            IdempotencyKey = "effect",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 2000.0,
            Summary = "Effect",
            Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 0)) }
        };
        _graph.Propose(effect);

        var causeId = EventId.Create(_worldId, 0);
        var effects = _graph.GetEffects(causeId);

        Assert.Single(effects);
        Assert.Equal(CausalLinkType.CausedBy, effects[0].Type);
        Assert.Equal(EventId.Create(_worldId, 1), effects[0].TargetEventId);
    }

    [Fact]
    public void GetEventsInRange_ReturnsCorrectEvents()
    {
        _graph.Propose(new EventProposal { IdempotencyKey = "a", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" });
        _graph.Propose(new EventProposal { IdempotencyKey = "b", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 2000, Summary = "B" });
        _graph.Propose(new EventProposal { IdempotencyKey = "c", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 3000, Summary = "C" });

        var events = _graph.GetEventsInRange(1500, 2500);

        Assert.Single(events);
        Assert.Equal("B", events[0].Summary);
    }

    [Fact]
    public void WouldCreateCycle_DetectsCycle()
    {
        // A -> B -> C
        _graph.Propose(new EventProposal { IdempotencyKey = "a", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" });
        _graph.Propose(new EventProposal { IdempotencyKey = "b", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 2000, Summary = "B", Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 0)) } });
        _graph.Propose(new EventProposal { IdempotencyKey = "c", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 3000, Summary = "C", Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 1)) } });

        // Now try to validate C causing A (would create cycle A->B->C->A)
        var c = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_worldId, 2))
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(3000, 2)
            .WithSummary("C")
            .Build();

        var result = _validator.Validate(c, CausalLink.CausedBy(EventId.Create(_worldId, 0)));
        Assert.False(result.IsValid);
        Assert.Contains("cycle", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void HasCausalPath_ReturnsTrueForConnectedEvents()
    {
        // A -> B -> C
        _graph.Propose(new EventProposal { IdempotencyKey = "a", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" });
        _graph.Propose(new EventProposal { IdempotencyKey = "b", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 2000, Summary = "B", Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 0)) } });
        _graph.Propose(new EventProposal { IdempotencyKey = "c", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 3000, Summary = "C", Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 1)) } });

        Assert.True(_graph.HasCausalPath(EventId.Create(_worldId, 0), EventId.Create(_worldId, 2)));
        Assert.False(_graph.HasCausalPath(EventId.Create(_worldId, 2), EventId.Create(_worldId, 0)));
    }

    [Fact]
    public void GetTransitiveCauses_ReturnsAncestors()
    {
        _graph.Propose(new EventProposal { IdempotencyKey = "a", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" });
        _graph.Propose(new EventProposal { IdempotencyKey = "b", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 2000, Summary = "B", Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 0)) } });
        _graph.Propose(new EventProposal { IdempotencyKey = "c", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 3000, Summary = "C", Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 1)) } });

        var causes = _graph.GetTransitiveCauses(EventId.Create(_worldId, 2), maxDepth: 5);
        Assert.Equal(2, causes.Count);
        Assert.Contains(EventId.Create(_worldId, 1), causes);
        Assert.Contains(EventId.Create(_worldId, 0), causes);
    }
}
