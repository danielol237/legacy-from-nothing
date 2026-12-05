using System.Collections.Generic;

namespace Legacy.NpcSim.CausalHistory;

public interface IEventAuthority
{
    EventProposalResult Propose(EventProposal proposal);
    IReadOnlyList<EventProposalResult> ProposeBatch(IReadOnlyList<EventProposal> proposals);
    HistoricalEvent? GetEvent(EventId id);
    bool TryGetEvent(EventId id, out HistoricalEvent evt);
}

public interface ICausalGraph : IEventAuthority
{
    // Causal queries (source = effect, target = cause)
    IReadOnlyList<CausalLink> GetCauses(EventId effectId);
    IReadOnlyList<CausalLink> GetEffects(EventId causeId);
    IReadOnlyList<CausalLink> GetIncomingLinks(EventId id);
    IReadOnlyList<CausalLink> GetOutgoingLinks(EventId id);
    IReadOnlyList<EventId> GetTransitiveCauses(EventId id, int maxDepth = 5);
    IReadOnlyList<EventId> GetTransitiveEffects(EventId id, int maxDepth = 5);
    bool HasCausalPath(EventId fromCause, EventId toEffect);
    bool WouldCreateCycle(EventId fromEffect, EventId toCause);

    // Event queries
    IReadOnlyList<HistoricalEvent> GetEventsInRange(double startGameTime, double endGameTime);
    IReadOnlyList<HistoricalEvent> GetEventsByCategory(EventCategory category, int limit = 100);
    IReadOnlyList<HistoricalEvent> GetEventsByEntity(EntityReference entity, int limit = 100);
    IReadOnlyList<HistoricalEvent> QueryEvents(EventQuery query);

    // Reference management
    bool HasIncomingCausalLinks(EventId id);
    bool HasOutgoingCausalLinksToPivotal(EventId id);
    bool AnyNpcKnows(EventId id); // Placeholder for future knowledge integration
}

public interface IEventProducer
{
    void QueueProposal(EventProposal proposal);
    EventProposalResult Propose(EventProposal proposal);
}

public readonly record struct EventQuery
{
    public double? StartTime { get; init; }
    public double? EndTime { get; init; }
    public EventCategory? Category { get; init; }
    public EventSignificance? MinSignificance { get; init; }
    public EntityReference? Entity { get; init; }
    public int Limit { get; init; }

    /// <summary>Default limit for callers that do not specify one.</summary>
    public const int DefaultLimit = 100;

    /// <summary>Effective limit, applying the default when unset or non-positive.</summary>
    public int EffectiveLimit => Limit > 0 ? Limit : DefaultLimit;
}
