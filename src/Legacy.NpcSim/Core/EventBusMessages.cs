using Legacy.NpcSim.CausalHistory;

namespace Legacy.NpcSim.Core;

public readonly record struct HistoricalEventCommitted
{
    public EventId EventId { get; init; }
    public EventSignificance Significance { get; init; }
    public double GameTimeSeconds { get; init; }
    public EventCategory Category { get; init; }
}

public readonly record struct EventProposalRejected
{
    public string IdempotencyKey { get; init; }
    public ValidationResult Reason { get; init; }
}
