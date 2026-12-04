using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace Legacy.NpcSim.CausalHistory;

/// <summary>Classification of event significance for retention policy.</summary>
public enum EventSignificance
{
    Trivial = 0,
    Routine = 1,
    Notable = 2,
    Significant = 3,
    Pivotal = 4
}

/// <summary>Category for indexing and querying.</summary>
public enum EventCategory
{
    Social,
    Economic,
    Physical,
    Biological,
    Informational,
    Organizational,
    Personal
}

/// <summary>Immutable record of a historical occurrence.</summary>
public sealed class HistoricalEvent
{
    public EventId Id { get; }
    public EventSignificance Significance { get; }
    public EventCategory Category { get; }

    // Temporal — authoritative timestamp + deterministic sequence
    public double GameTimeSeconds { get; }
    public int SequenceIndex { get; }
    public double DurationSeconds { get; }

    // Spatial (abstract; Unity bridge maps to world positions)
    public string? LocationDescriptor { get; }

    // Participants
    public IReadOnlyList<EventParticipant> Participants { get; }

    // Causal — OUTGOING edges from this event (pointing to CAUSES)
    public IReadOnlyList<CausalLink> Causes { get; }
    public IReadOnlyList<CausalLink> Enablers { get; }
    public IReadOnlyList<CausalLink> Motivations { get; }
    public IReadOnlyList<CausalLink> Triggers { get; }

    // State Changes (authoritative world mutations applied by this event)
    // NOTE: Stage 3A records validated historical events; it does NOT mutate world state.
    // Future state-changing operations must have a consistency/recovery strategy
    // so successful mutations cannot silently disappear from history.
    public IReadOnlyList<StateChange> StateChanges { get; }

    // Evidence produced by this event
    public IReadOnlyList<EvidenceReference> EvidenceProduced { get; }

    // Witnesses at the moment of occurrence
    public IReadOnlyList<EventWitness> Witnesses { get; }

    // Narrative
    public string Summary { get; }
    public string? DetailedAccount { get; }

    // Metadata
    public bool IsVerified { get; }
    public DateTimeOffset RealWorldRecordedAt { get; }

    private HistoricalEvent(Builder b)
    {
        Id = b.Id;
        Significance = b.Significance;
        Category = b.Category;
        GameTimeSeconds = b.GameTimeSeconds;
        SequenceIndex = b.SequenceIndex;
        DurationSeconds = b.DurationSeconds;
        LocationDescriptor = b.LocationDescriptor;
        Participants = b.Participants.ToImmutableList();
        Causes = b.Causes.ToImmutableList();
        Enablers = b.Enablers.ToImmutableList();
        Motivations = b.Motivations.ToImmutableList();
        Triggers = b.Triggers.ToImmutableList();
        StateChanges = b.StateChanges.ToImmutableList();
        EvidenceProduced = b.EvidenceProduced.ToImmutableList();
        Witnesses = b.Witnesses.ToImmutableList();
        Summary = b.Summary;
        DetailedAccount = b.DetailedAccount;
        IsVerified = b.IsVerified;
        RealWorldRecordedAt = b.RealWorldRecordedAt;
    }

    public sealed class Builder
    {
        public EventId Id { get; set; } = EventId.Empty;
        public EventSignificance Significance { get; set; } = EventSignificance.Trivial;
        public EventCategory Category { get; set; } = EventCategory.Personal;
        public double GameTimeSeconds { get; set; }
        public int SequenceIndex { get; set; }
        public double DurationSeconds { get; set; }
        public string? LocationDescriptor { get; set; }
        public List<EventParticipant> Participants { get; } = new();
        public List<CausalLink> Causes { get; } = new();
        public List<CausalLink> Enablers { get; } = new();
        public List<CausalLink> Motivations { get; } = new();
        public List<CausalLink> Triggers { get; } = new();
        public List<StateChange> StateChanges { get; } = new();
        public List<EvidenceReference> EvidenceProduced { get; } = new();
        public List<EventWitness> Witnesses { get; } = new();
        public string Summary { get; set; } = string.Empty;
        public string? DetailedAccount { get; set; }
        public bool IsVerified { get; set; } = true;
        public DateTimeOffset RealWorldRecordedAt { get; set; } = DateTimeOffset.UtcNow;

        public Builder WithId(EventId id) { Id = id; return this; }
        public Builder WithSignificance(EventSignificance s) { Significance = s; return this; }
        public Builder WithCategory(EventCategory c) { Category = c; return this; }
        public Builder WithTime(double gameTimeSeconds, int sequenceIndex = 0) { GameTimeSeconds = gameTimeSeconds; SequenceIndex = sequenceIndex; return this; }
        public Builder WithDuration(double seconds) { DurationSeconds = seconds; return this; }
        public Builder WithLocation(string? descriptor) { LocationDescriptor = descriptor; return this; }
        public Builder AddParticipant(EventParticipant p) { Participants.Add(p); return this; }
        public Builder AddParticipants(IEnumerable<EventParticipant> ps) { Participants.AddRange(ps); return this; }
        public Builder AddCause(CausalLink link) { Causes.Add(link); return this; }
        public Builder AddEnabler(CausalLink link) { Enablers.Add(link); return this; }
        public Builder AddMotivation(CausalLink link) { Motivations.Add(link); return this; }
        public Builder AddTrigger(CausalLink link) { Triggers.Add(link); return this; }
        public Builder AddStateChange(StateChange sc) { StateChanges.Add(sc); return this; }
        public Builder AddEvidence(EvidenceReference er) { EvidenceProduced.Add(er); return this; }
        public Builder AddWitness(EventWitness ew) { Witnesses.Add(ew); return this; }
        public Builder WithSummary(string s) { Summary = s; return this; }
        public Builder WithDetail(string? d) { DetailedAccount = d; return this; }
        public Builder WithVerified(bool v) { IsVerified = v; return this; }

        public HistoricalEvent Build()
        {
            if (!Id.IsValid) throw new InvalidOperationException("EventId must be valid");
            if (string.IsNullOrWhiteSpace(Summary)) throw new InvalidOperationException("Summary required");
            return new HistoricalEvent(this);
        }
    }
}
