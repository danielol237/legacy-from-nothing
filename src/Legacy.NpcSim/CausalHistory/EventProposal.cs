using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.CausalHistory;

/// <summary>Proposal for a new historical event. Requires an idempotency key for duplicate prevention.</summary>
public sealed class EventProposal
{
    public string IdempotencyKey { get; init; } = string.Empty;
    public EventSignificance Significance { get; init; }
    public EventCategory Category { get; init; }
    public double GameTimeSeconds { get; init; }
    public IReadOnlyList<EventParticipant> Participants { get; init; } = Array.Empty<EventParticipant>();
    public IReadOnlyList<CausalLink> Causes { get; init; } = Array.Empty<CausalLink>();
    public IReadOnlyList<CausalLink> Enablers { get; init; } = Array.Empty<CausalLink>();
    public IReadOnlyList<CausalLink> Motivations { get; init; } = Array.Empty<CausalLink>();
    public IReadOnlyList<CausalLink> Triggers { get; init; } = Array.Empty<CausalLink>();
    public IReadOnlyList<StateChange> StateChanges { get; init; } = Array.Empty<StateChange>();
    public string Summary { get; init; } = string.Empty;
    public string? DetailedAccount { get; init; }
}

public sealed class EventProposalResult
{
    public bool Accepted { get; init; }
    public HistoricalEvent? CommittedEvent { get; init; }
    public ValidationResult Validation { get; init; }
    public bool WasDuplicate { get; init; }
    public EventId? DuplicateOf { get; init; }

    public static EventProposalResult AcceptedEvent(HistoricalEvent evt) => new() { Accepted = true, CommittedEvent = evt };
    public static EventProposalResult Rejected(ValidationResult v) => new() { Accepted = false, Validation = v };
    public static EventProposalResult Duplicate(EventId existing) => new() { Accepted = true, WasDuplicate = true, DuplicateOf = existing };
    public static EventProposalResult Conflict(EventId existing, string message) => new() { Accepted = false, Validation = ValidationResult.Invalid(message), DuplicateOf = existing };
}
