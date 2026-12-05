using System;
using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class IdempotencyAtomicityTests
{
    private readonly Guid _worldId = Guid.NewGuid();
    private readonly CausalGraph _graph;

    public IdempotencyAtomicityTests()
    {
        _graph = new CausalGraph(_worldId);
    }

    [Fact]
    public void FailedCommit_DoesNotRegisterKey()
    {
        // Create a proposal that will fail validation
        var bad = new EventProposal
        {
            IdempotencyKey = "fail",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = double.NaN, // Invalid
            Summary = "Bad"
        };

        var r1 = _graph.Propose(bad);
        Assert.False(r1.Accepted);

        // Retry with valid data
        var good = new EventProposal
        {
            IdempotencyKey = "fail",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "Good"
        };

        var r2 = _graph.Propose(good);
        Assert.True(r2.Accepted);
        Assert.False(r2.WasDuplicate);
    }

    [Fact]
    public void SuccessfulCommit_AtomicallyRegistersKey()
    {
        var p = new EventProposal
        {
            IdempotencyKey = "atomic",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "Test"
        };

        var r1 = _graph.Propose(p);
        Assert.True(r1.Accepted);
        Assert.False(r1.WasDuplicate);

        // Second attempt should be duplicate
        var r2 = _graph.Propose(p);
        Assert.True(r2.WasDuplicate);
        Assert.Equal(r1.CommittedEvent!.Id, r2.DuplicateOf);
    }
}
