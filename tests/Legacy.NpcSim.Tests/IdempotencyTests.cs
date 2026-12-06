using Legacy.NpcSim.CausalHistory;
using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class IdempotencyTests
{
    private readonly Guid _worldId = Guid.NewGuid();
    private readonly CausalGraph _graph;

    public IdempotencyTests()
    {
        _graph = new CausalGraph(_worldId);
    }

    [Fact]
    public void RepeatedKey_ReturnsOriginalEvent()
    {
        var proposal = new EventProposal
        {
            IdempotencyKey = "test:1",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "First"
        };

        var r1 = _graph.Propose(proposal);
        Assert.True(r1.Accepted);
        Assert.False(r1.WasDuplicate);

        var r2 = _graph.Propose(proposal);
        Assert.True(r2.Accepted);
        Assert.True(r2.WasDuplicate);
        Assert.Equal(r1.CommittedEvent!.Id, r2.DuplicateOf);
        Assert.Null(r2.CommittedEvent);
    }

    [Fact]
    public void ConflictingPayloadSameKey_ReturnsConflict()
    {
        var p1 = new EventProposal { IdempotencyKey = "key", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" };
        _graph.Propose(p1);

        var p2 = new EventProposal { IdempotencyKey = "key", Significance = EventSignificance.Significant, Category = EventCategory.Economic, GameTimeSeconds = 2000, Summary = "B" };
        var r2 = _graph.Propose(p2);

        Assert.False(r2.Accepted);
        Assert.False(r2.WasDuplicate);
        Assert.Contains("different payload", r2.Validation.ErrorMessage);
    }

    [Fact]
    public void RejectedThenRetried_DoesNotReserveKey()
    {
        var bad = new EventProposal { IdempotencyKey = "retry", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = double.NaN, Summary = "Bad" };
        var r1 = _graph.Propose(bad);
        Assert.False(r1.Accepted);

        var good = new EventProposal { IdempotencyKey = "retry", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "Good" };
        var r2 = _graph.Propose(good);
        Assert.True(r2.Accepted);
        Assert.False(r2.WasDuplicate);
    }

    [Fact]
    public void EmptyKey_Rejected()
    {
        var p = new EventProposal { IdempotencyKey = "", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "X" };
        var r = _graph.Propose(p);
        Assert.False(r.Accepted);
        Assert.Contains("IdempotencyKey", r.Validation.ErrorMessage);
    }

    [Fact]
    public void NullProposal_Rejected()
    {
        var r = _graph.Propose(null!);
        Assert.False(r.Accepted);
        Assert.Contains("null", r.Validation.ErrorMessage);
    }
}
