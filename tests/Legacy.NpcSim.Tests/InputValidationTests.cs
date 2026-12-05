using Legacy.NpcSim.CausalHistory;
using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class InputValidationTests
{
    private readonly Guid _worldId = Guid.NewGuid();
    private readonly CausalGraph _graph;

    public InputValidationTests()
    {
        _graph = new CausalGraph(_worldId);
    }

    [Fact]
    public void GameTimeNaN_Rejected()
    {
        var p = new EventProposal { IdempotencyKey = "k", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = double.NaN, Summary = "X" };
        var r = _graph.Propose(p);
        Assert.False(r.Accepted);
        Assert.Contains("finite", r.Validation.ErrorMessage);
    }

    [Fact]
    public void GameTimeInfinity_Rejected()
    {
        var p = new EventProposal { IdempotencyKey = "k", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = double.PositiveInfinity, Summary = "X" };
        var r = _graph.Propose(p);
        Assert.False(r.Accepted);
        Assert.Contains("finite", r.Validation.ErrorMessage);
    }

    [Fact]
    public void InvalidSignificance_Rejected()
    {
        var p = new EventProposal { IdempotencyKey = "k", Significance = (EventSignificance)999, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "X" };
        var r = _graph.Propose(p);
        Assert.False(r.Accepted);
        Assert.Contains("Significance", r.Validation.ErrorMessage);
    }

    [Fact]
    public void InvalidCategory_Rejected()
    {
        var p = new EventProposal { IdempotencyKey = "k", Significance = EventSignificance.Notable, Category = (EventCategory)999, GameTimeSeconds = 1000, Summary = "X" };
        var r = _graph.Propose(p);
        Assert.False(r.Accepted);
        Assert.Contains("Category", r.Validation.ErrorMessage);
    }

    [Fact]
    public void MissingSummary_Rejected()
    {
        var p = new EventProposal { IdempotencyKey = "k", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "" };
        var r = _graph.Propose(p);
        Assert.False(r.Accepted);
        Assert.Contains("Summary", r.Validation.ErrorMessage);
    }

    [Fact]
    public void InvalidParticipant_Rejected()
    {
        var p = new EventProposal
        {
            IdempotencyKey = "k",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "X",
            Participants = new[] { new EventParticipant { Entity = default, Role = ParticipantRole.PrimaryActor } }
        };
        var r = _graph.Propose(p);
        Assert.False(r.Accepted);
        Assert.Contains("Participant", r.Validation.ErrorMessage);
    }

    [Fact]
    public void ConfidenceNaN_Rejected()
    {
        _graph.Propose(new EventProposal { IdempotencyKey = "cause", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "Cause" });
        var causeId = EventId.Create(_worldId, 0);
        var p = new EventProposal
        {
            IdempotencyKey = "effect",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 2000,
            Summary = "Effect",
            Causes = new[] { CausalLink.CausedBy(causeId, float.NaN) }
        };
        var r = _graph.Propose(p);
        Assert.False(r.Accepted);
        Assert.Contains("Confidence", r.Validation.ErrorMessage);
    }
}
