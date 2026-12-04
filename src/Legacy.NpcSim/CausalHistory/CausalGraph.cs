using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Legacy.NpcSim.CausalHistory;

public sealed class CausalGraph : ICausalGraph
{
    private readonly Dictionary<EventId, HistoricalEvent> _events = new();
    private readonly Dictionary<EventId, List<CausalLink>> _outgoingLinks = new(); // effect -> causes
    private readonly Dictionary<EventId, List<CausalLink>> _incomingLinks = new();  // cause -> effects
    private readonly List<EventId> _timeOrderedEvents = new();
    private long _nextSequence = 0;
    private readonly Guid _worldId;

    public CausalGraph(Guid worldId)
    {
        _worldId = worldId;
    }

    // For save/load: restore sequence counter
    public void SetNextSequence(long nextSequence) => _nextSequence = nextSequence;
    public long GetNextSequence() => _nextSequence;

    public EventProposalResult Propose(EventProposal proposal)
    {
        if (string.IsNullOrWhiteSpace(proposal.IdempotencyKey))
            return EventProposalResult.Rejected(ValidationResult.Invalid("IdempotencyKey required"));

        // Check for duplicate idempotency key
        var existing = FindByIdempotencyKey(proposal.IdempotencyKey);
        if (existing != null)
            return EventProposalResult.Duplicate(existing.Id);

        // Validate all causal links
        var validation = ValidateProposal(proposal);
        if (!validation.IsValid)
            return EventProposalResult.Rejected(validation);

        // Assign EventId
        var eventId = EventId.Create(_worldId, _nextSequence++);
        var sequenceIndex = _timeOrderedEvents.Count; // deterministic ordering

        // Build HistoricalEvent
        var builder = new HistoricalEvent.Builder()
            .WithId(eventId)
            .WithSignificance(proposal.Significance)
            .WithCategory(proposal.Category)
            .WithTime(proposal.GameTimeSeconds, sequenceIndex)
            .AddParticipants(proposal.Participants)
            .AddStateChangeRange(proposal.StateChanges)
            .WithSummary(proposal.Summary)
            .WithDetail(proposal.DetailedAccount);

        foreach (var link in proposal.Causes)
            builder.AddCause(link);

        var historicalEvent = builder.Build();

        // Commit to graph
        CommitEvent(historicalEvent);

        return EventProposalResult.Accepted(historicalEvent);
    }

    public IReadOnlyList<EventProposalResult> ProposeBatch(IReadOnlyList<EventProposal> proposals)
    {
        var results = new List<EventProposalResult>(proposals.Count);
        foreach (var p in proposals)
            results.Add(Propose(p));
        return results;
    }

    public HistoricalEvent? GetEvent(EventId id) => _events.TryGetValue(id, out var evt) ? evt : null;

    public bool TryGetEvent(EventId id, out HistoricalEvent evt) => _events.TryGetValue(id, out evt);

    public IReadOnlyList<CausalLink> GetCauses(EventId effectId)
    {
        if (_outgoingLinks.TryGetValue(effectId, out var links))
            return links.Where(l => l.IsTemporalCausal()).ToImmutableList();
        return ImmutableList<CausalLink>.Empty;
    }

    public IReadOnlyList<CausalLink> GetEffects(EventId causeId)
    {
        if (_incomingLinks.TryGetValue(causeId, out var links))
            return links.Where(l => l.IsTemporalCausal()).ToImmutableList();
        return ImmutableList<CausalLink>.Empty;
    }

    public IReadOnlyList<CausalLink> GetIncomingLinks(EventId id)
    {
        if (_incomingLinks.TryGetValue(id, out var links))
            return links.ToImmutableList();
        return ImmutableList<CausalLink>.Empty;
    }

    public IReadOnlyList<CausalLink> GetOutgoingLinks(EventId id)
    {
        if (_outgoingLinks.TryGetValue(id, out var links))
            return links.ToImmutableList();
        return ImmutableList<CausalLink>.Empty;
    }

    public IReadOnlyList<EventId> GetTransitiveCauses(EventId id, int maxDepth = 5)
    {
        var visited = new HashSet<EventId>();
        var result = new List<EventId>();
        var queue = new Queue<(EventId Id, int Depth)>();
        queue.Enqueue((id, 0));

        while (queue.Count > 0)
        {
            var (current, depth) = queue.Dequeue();
            if (depth >= maxDepth || !visited.Add(current)) continue;

            foreach (var link in GetCauses(current))
            {
                if (link.IsTemporalCausal())
                {
                    result.Add(link.TargetEventId);
                    queue.Enqueue((link.TargetEventId, depth + 1));
                }
            }
        }
        return result.ToImmutableList();
    }

    public IReadOnlyList<EventId> GetTransitiveEffects(EventId id, int maxDepth = 5)
    {
        var visited = new HashSet<EventId>();
        var result = new List<EventId>();
        var queue = new Queue<(EventId Id, int Depth)>();
        queue.Enqueue((id, 0));

        while (queue.Count > 0)
        {
            var (current, depth) = queue.Dequeue();
            if (depth >= maxDepth || !visited.Add(current)) continue;

            foreach (var link in GetEffects(current))
            {
                if (link.IsTemporalCausal())
                {
                    result.Add(link.TargetEventId);
                    queue.Enqueue((link.TargetEventId, depth + 1));
                }
            }
        }
        return result.ToImmutableList();
    }

    public bool HasCausalPath(EventId fromCause, EventId toEffect)
    {
        var visited = new HashSet<EventId>();
        var queue = new Queue<EventId>();
        queue.Enqueue(fromCause);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current.Equals(toEffect)) return true;
            if (!visited.Add(current)) continue;

            foreach (var link in GetEffects(current))
            {
                if (link.IsTemporalCausal())
                    queue.Enqueue(link.TargetEventId);
            }
        }
        return false;
    }

    public bool WouldCreateCycle(EventId fromEffect, EventId toCause)
    {
        // Adding edge fromEffect -> toCause would create cycle if toCause can reach fromEffect
        return HasCausalPath(toCause, fromEffect);
    }

    public IReadOnlyList<HistoricalEvent> GetEventsInRange(double startGameTime, double endGameTime)
    {
        var result = new List<HistoricalEvent>();
        foreach (var id in _timeOrderedEvents)
        {
            var evt = _events[id];
            if (evt.GameTimeSeconds >= startGameTime && evt.GameTimeSeconds <= endGameTime)
                result.Add(evt);
            else if (evt.GameTimeSeconds > endGameTime)
                break;
        }
        return result.ToImmutableList();
    }

    public IReadOnlyList<HistoricalEvent> GetEventsByCategory(EventCategory category, int limit = 100)
    {
        return _events.Values
            .Where(e => e.Category == category)
            .OrderByDescending(e => e.GameTimeSeconds)
            .Take(limit)
            .ToImmutableList();
    }

    public IReadOnlyList<HistoricalEvent> GetEventsByEntity(EntityReference entity, int limit = 100)
    {
        return _events.Values
            .Where(e => e.Participants.Any(p => p.Entity.Equals(entity)))
            .OrderByDescending(e => e.GameTimeSeconds)
            .Take(limit)
            .ToImmutableList();
    }

    public IReadOnlyList<HistoricalEvent> QueryEvents(EventQuery query)
    {
        IEnumerable<HistoricalEvent> filtered = _events.Values;

        if (query.StartTime.HasValue)
            filtered = filtered.Where(e => e.GameTimeSeconds >= query.StartTime.Value);
        if (query.EndTime.HasValue)
            filtered = filtered.Where(e => e.GameTimeSeconds <= query.EndTime.Value);
        if (query.Category.HasValue)
            filtered = filtered.Where(e => e.Category == query.Category.Value);
        if (query.MinSignificance.HasValue)
            filtered = filtered.Where(e => e.Significance >= query.MinSignificance.Value);
        if (query.Entity.HasValue)
            filtered = filtered.Where(e => e.Participants.Any(p => p.Entity.Equals(query.Entity.Value)));

        return filtered
            .OrderByDescending(e => e.GameTimeSeconds)
            .Take(query.Limit)
            .ToImmutableList();
    }

    public bool HasIncomingCausalLinks(EventId id) => _incomingLinks.ContainsKey(id);

    public bool HasOutgoingCausalLinksToPivotal(EventId id)
    {
        if (!_outgoingLinks.TryGetValue(id, out var links)) return false;
        foreach (var link in links)
        {
            if (link.IsTemporalCausal() && _events.TryGetValue(link.TargetEventId, out var target))
            {
                if (target.Significance >= EventSignificance.Pivotal) return true;
            }
        }
        return false;
    }

    public bool AnyNpcKnows(EventId id) => false; // Stage 3A: not implemented

    public void MarkArchived(EventId originalId, EventId summaryId) { } // Stage 3A: not implemented

    public EventId? GetSummaryFor(EventId archivedId) => null; // Stage 3A: not implemented

    private ValidationResult ValidateProposal(EventProposal proposal)
    {
        // Validate causal links reference existing events
        foreach (var link in proposal.Causes)
        {
            if (!_events.ContainsKey(link.TargetEventId))
                return ValidationResult.Invalid($"Causal link references non-existent event {link.TargetEventId}");

            if (!_events.TryGetValue(link.TargetEventId, out var targetEvent))
                return ValidationResult.Invalid($"Target event {link.TargetEventId} not found");

            // Validate chronological ordering
            if (link.IsTemporalCausal())
            {
                if (targetEvent.GameTimeSeconds > proposal.GameTimeSeconds)
                    return ValidationResult.Invalid($"Cause {link.TargetEventId} occurs after proposed event");

                if (targetEvent.GameTimeSeconds == proposal.GameTimeSeconds && targetEvent.SequenceIndex >= _timeOrderedEvents.Count)
                    return ValidationResult.Invalid($"Simultaneous cause has invalid sequence");
            }
        }

        return ValidationResult.Valid();
    }

    private HistoricalEvent? FindByIdempotencyKey(string key)
    {
        // In Stage 3A, we don't persist idempotency keys; this is a placeholder
        // Real implementation would maintain a Dictionary<string, EventId>
        return null;
    }

    private void CommitEvent(HistoricalEvent evt)
    {
        _events[evt.Id] = evt;
        _timeOrderedEvents.Add(evt.Id);

        // Build adjacency lists
        foreach (var link in evt.Causes)
            AddLink(_outgoingLinks, evt.Id, link);
        foreach (var link in evt.Enablers)
            AddLink(_outgoingLinks, evt.Id, link);
        foreach (var link in evt.Motivations)
            AddLink(_outgoingLinks, evt.Id, link);
        foreach (var link in evt.Triggers)
            AddLink(_outgoingLinks, evt.Id, link);

        // Incoming links (reverse direction)
        foreach (var link in evt.Causes)
            AddLink(_incomingLinks, link.TargetEventId, new CausalLink { TargetEventId = evt.Id, Type = link.Type, Confidence = link.Confidence, Reasoning = link.Reasoning });
        foreach (var link in evt.Enablers)
            AddLink(_incomingLinks, link.TargetEventId, new CausalLink { TargetEventId = evt.Id, Type = link.Type, Confidence = link.Confidence, Reasoning = link.Reasoning });
        foreach (var link in evt.Motivations)
            AddLink(_incomingLinks, link.TargetEventId, new CausalLink { TargetEventId = evt.Id, Type = link.Type, Confidence = link.Confidence, Reasoning = link.Reasoning });
        foreach (var link in evt.Triggers)
            AddLink(_incomingLinks, link.TargetEventId, new CausalLink { TargetEventId = evt.Id, Type = link.Type, Confidence = link.Confidence, Reasoning = link.Reasoning });
    }

    private static void AddLink(Dictionary<EventId, List<CausalLink>> dict, EventId key, CausalLink link)
    {
        if (!dict.TryGetValue(key, out var list))
        {
            list = new List<CausalLink>();
            dict[key] = list;
        }
        list.Add(link);
    }
}
