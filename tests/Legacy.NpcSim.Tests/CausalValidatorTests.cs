using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class CausalValidatorTests
{
    private readonly Guid _worldId = Guid.NewGuid();
    private readonly CausalGraph _graph;
    private readonly CausalValidator _validator;

    public CausalValidatorTests()
    {
        _graph = new CausalGraph(_worldId);
        _validator = new CausalValidator(_graph);
    }

    [Fact]
    public void Validate_ValidCausalLink_ReturnsValid()
    {
        var causeResult = _graph.Propose(new EventProposal { IdempotencyKey = "cause", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "Cause" });
        Assert.True(causeResult.Accepted);
        var causeId = causeResult.CommittedEvent!.Id;

        var effect = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_worldId, 1))
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(2000, 1)
            .WithSummary("Effect")
            .AddCause(CausalLink.CausedBy(causeId))
            .Build();

        var result = _validator.Validate(effect, CausalLink.CausedBy(causeId));
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_CauseAfterEffect_ReturnsInvalid()
    {
        var effect = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_worldId, 1))
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(1000, 1)
            .WithSummary("Effect")
            .Build();

        var causeResult = _graph.Propose(new EventProposal { IdempotencyKey = "future-cause", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 2000, Summary = "Future cause" });
        Assert.True(causeResult.Accepted);
        var futureCause = causeResult.CommittedEvent!.Id;

        var result = _validator.Validate(effect, CausalLink.CausedBy(futureCause));
        Assert.False(result.IsValid);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Validate_SimultaneousCauseWithHigherSequence_ReturnsInvalid()
    {
        // Cause at 1000, sequence 1 (comes AFTER effect at seq 0)
        var causeResult = _graph.Propose(new EventProposal { IdempotencyKey = "bad-cause", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "Bad cause" });
        Assert.True(causeResult.Accepted);
        var badCause = causeResult.CommittedEvent!.Id;

        var effect = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_worldId, 0))
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(1000, 0)
            .WithSummary("Effect")
            .Build();

        var result = _validator.Validate(effect, CausalLink.CausedBy(badCause));
        Assert.False(result.IsValid);
        Assert.Contains("sequence", result.ErrorMessage);
    }

    [Fact]
    public void Validate_CycleDetection_ReturnsInvalid()
    {
        _graph.Propose(new EventProposal { IdempotencyKey = "a", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" });
        _graph.Propose(new EventProposal { IdempotencyKey = "b", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 2000, Summary = "B", Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 0)) } });
        _graph.Propose(new EventProposal { IdempotencyKey = "c", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 3000, Summary = "C", Causes = new[] { CausalLink.CausedBy(EventId.Create(_worldId, 1)) } });

        var c = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_worldId, 2))
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(3000, 2)
            .WithSummary("C")
            .Build();

        var result = _validator.Validate(c, CausalLink.CausedBy(EventId.Create(_worldId, 0)));
        Assert.False(result.IsValid);
        Assert.Contains("cycle", result.ErrorMessage);
    }

    [Fact]
    public void Validate_ConfidenceOutOfRange_ReturnsInvalid()
    {
        var causeResult = _graph.Propose(new EventProposal { IdempotencyKey = "cause", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "Cause" });
        Assert.True(causeResult.Accepted);
        var causeId = causeResult.CommittedEvent!.Id;

        var effect = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_worldId, 1))
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(2000, 1)
            .WithSummary("Effect")
            .Build();

        var result = _validator.Validate(effect, CausalLink.CausedBy(causeId, 1.5f));
        Assert.False(result.IsValid);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Validate_ConfidenceNaN_ReturnsInvalid()
    {
        var causeResult = _graph.Propose(new EventProposal { IdempotencyKey = "cause", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "Cause" });
        Assert.True(causeResult.Accepted);
        var causeId = causeResult.CommittedEvent!.Id;

        var effect = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_worldId, 1))
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(2000, 1)
            .WithSummary("Effect")
            .Build();

        var result = _validator.Validate(effect, CausalLink.CausedBy(causeId, float.NaN));
        Assert.False(result.IsValid);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Validate_ConfidenceInfinity_ReturnsInvalid()
    {
        var causeResult = _graph.Propose(new EventProposal { IdempotencyKey = "cause", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "Cause" });
        Assert.True(causeResult.Accepted);
        var causeId = causeResult.CommittedEvent!.Id;

        var effect = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_worldId, 1))
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(2000, 1)
            .WithSummary("Effect")
            .Build();

        var result = _validator.Validate(effect, CausalLink.CausedBy(causeId, float.PositiveInfinity));
        Assert.False(result.IsValid);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Validate_ContradictsBetweenVerifiedEvents_ReturnsInvalid()
    {
        _graph.Propose(new EventProposal { IdempotencyKey = "a", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" });
        var aId = EventId.Create(_worldId, 0);

        _graph.Propose(new EventProposal { IdempotencyKey = "b", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 2000, Summary = "B" });
        var b = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_worldId, 1))
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(2000, 1)
            .WithSummary("B")
            .Build();

        var result = _validator.Validate(b, CausalLink.Contradicts(aId));
        Assert.False(result.IsValid);
        Assert.NotNull(result.ErrorMessage);
    }
}
