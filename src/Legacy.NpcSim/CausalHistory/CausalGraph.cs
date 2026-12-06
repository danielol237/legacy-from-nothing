using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;

namespace Legacy.NpcSim.CausalHistory;

public sealed class CausalGraph : ICausalGraph, IEventProducer
{
    private readonly Dictionary<EventId, HistoricalEvent> _events = new();
    private readonly Dictionary<EventId, List<CausalLink>> _outgoingLinks = new();
    private readonly Dictionary<EventId, List<CausalLink>> _incomingLinks = new();
    private readonly List<EventId> _timeOrderedEvents = new();
    private long _nextSequence = 0;
    private Guid _worldId;
    private bool _worldIdLocked = false;
    private readonly Dictionary<string, EventId> _idempotencyKeys = new();
    private readonly Dictionary<string, string> _idempotencyPayloads = new();

    public CausalGraph(Guid worldId)
    {
        if (worldId == Guid.Empty)
            throw new ArgumentException("WorldId cannot be empty", nameof(worldId));
        _worldId = worldId;
    }

    public Guid WorldId => _worldId;

    public void SetNextSequence(long nextSequence)
    {
        if (nextSequence < 0)
            throw new ArgumentException("Sequence cannot be negative", nameof(nextSequence));
        if (_nextSequence > 0 && nextSequence < _nextSequence)
            throw new InvalidOperationException("Cannot move sequence backwards after event recording");
        _nextSequence = nextSequence;
    }

    public long GetNextSequence() => _nextSequence;
    public Guid GetWorldId() => _worldId;

    public void RestoreWorldId(Guid worldId)
    {
        if (_worldIdLocked)
            throw new InvalidOperationException("WorldId cannot be changed after events have been recorded");
        if (worldId == Guid.Empty)
            throw new ArgumentException("WorldId cannot be empty", nameof(worldId));
        _worldId = worldId;
    }

    public void LockWorldId() => _worldIdLocked = true;

    public IReadOnlyDictionary<string, EventId> IdempotencyKeys => _idempotencyKeys;
    public IReadOnlyDictionary<string, string> IdempotencyPayloads => _idempotencyPayloads;
    public void RestoreIdempotencyKeys(IReadOnlyDictionary<string, EventId> keys)
    {
        _idempotencyKeys.Clear();
        foreach (var kv in keys)
            _idempotencyKeys[kv.Key] = kv.Value;
    }
    public void RestoreIdempotencyPayloads(IReadOnlyDictionary<string, string> payloads)
    {
        _idempotencyPayloads.Clear();
        foreach (var kv in payloads)
            _idempotencyPayloads[kv.Key] = kv.Value;
    }

    public EventProposalResult Propose(EventProposal proposal)
    {
        if (proposal == null)
            return EventProposalResult.Rejected(ValidationResult.Invalid("Proposal cannot be null"));

        if (string.IsNullOrWhiteSpace(proposal.IdempotencyKey))
            return EventProposalResult.Rejected(ValidationResult.Invalid("IdempotencyKey required"));

        if (_idempotencyKeys.TryGetValue(proposal.IdempotencyKey, out var existingId))
        {
            var payload = GetProposalPayload(proposal);
            if (_idempotencyPayloads.TryGetValue(proposal.IdempotencyKey, out var existingPayload) && existingPayload == payload)
                return EventProposalResult.Duplicate(existingId);
            else
                return EventProposalResult.Conflict(existingId, "Idempotency key already used with different payload");
        }

        var validation = ValidateProposal(proposal);
        if (!validation.IsValid)
            return EventProposalResult.Rejected(validation);

        if (_nextSequence >= long.MaxValue)
            return EventProposalResult.Rejected(ValidationResult.Invalid("Event sequence exhausted"));

        var eventId = EventId.Create(_worldId, _nextSequence);
        var sequenceIndex = _timeOrderedEvents.Count;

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
        foreach (var link in proposal.Enablers)
            builder.AddEnabler(link);
        foreach (var link in proposal.Motivations)
            builder.AddMotivation(link);
        foreach (var link in proposal.Triggers)
            builder.AddTrigger(link);

        var historicalEvent = builder.Build();

        var validator = new CausalValidator(this);
        foreach (var link in historicalEvent.Causes)
        {
            var v = validator.Validate(historicalEvent, link);
            if (!v.IsValid)
                return EventProposalResult.Rejected(v);
        }
        foreach (var link in historicalEvent.Enablers)
        {
            var v = validator.Validate(historicalEvent, link);
            if (!v.IsValid)
                return EventProposalResult.Rejected(v);
        }
        foreach (var link in historicalEvent.Motivations)
        {
            var v = validator.Validate(historicalEvent, link);
            if (!v.IsValid)
                return EventProposalResult.Rejected(v);
        }
        foreach (var link in historicalEvent.Triggers)
        {
            var v = validator.Validate(historicalEvent, link);
            if (!v.IsValid)
                return EventProposalResult.Rejected(v);
        }

        // Prepare all mutations before publishing
        var newEvent = historicalEvent;
        var newEventId = eventId;
        var newSequence = _nextSequence + 1;
        var newPayload = GetProposalPayload(proposal);

        // Prepare adjacency changes in temporary structures
        var newOutgoingLinks = new Dictionary<EventId, List<CausalLink>>(_outgoingLinks);
        var newIncomingLinks = new Dictionary<EventId, List<CausalLink>>(_incomingLinks);

        foreach (var link in newEvent.Causes)
            AddLink(newOutgoingLinks, newEventId, link);
        foreach (var link in newEvent.Enablers)
            AddLink(newOutgoingLinks, newEventId, link);
        foreach (var link in newEvent.Motivations)
            AddLink(newOutgoingLinks, newEventId, link);
        foreach (var link in newEvent.Triggers)
            AddLink(newOutgoingLinks, newEventId, link);

        foreach (var link in newEvent.Causes)
            AddLink(newIncomingLinks, link.TargetEventId, new CausalLink { TargetEventId = newEventId, Type = link.Type, Confidence = link.Confidence, Reasoning = link.Reasoning });
        foreach (var link in newEvent.Enablers)
            AddLink(newIncomingLinks, link.TargetEventId, new CausalLink { TargetEventId = newEventId, Type = link.Type, Confidence = link.Confidence, Reasoning = link.Reasoning });
        foreach (var link in newEvent.Motivations)
            AddLink(newIncomingLinks, link.TargetEventId, new CausalLink { TargetEventId = newEventId, Type = link.Type, Confidence = link.Confidence, Reasoning = link.Reasoning });
        foreach (var link in newEvent.Triggers)
            AddLink(newIncomingLinks, link.TargetEventId, new CausalLink { TargetEventId = newEventId, Type = link.Type, Confidence = link.Confidence, Reasoning = link.Reasoning });

        // Publish all state atomically. Every ordinary failure (null checks, finite
        // checks, enum checks, reference checks, confidence checks, cycle checks,
        // allocation of the event and of the temporary adjacency maps) has already
        // happened above, so this block cannot fail from ordinary exceptions.
        //
        // Catastrophic limitation: an unrecoverable out-of-memory condition during
        // the assignments below (for example while copying the temporary maps back)
        // can still leave the graph partially published. This cannot reasonably be
        // rolled back and is accepted for Stage 3A.
        _events[newEventId] = newEvent;
        _timeOrderedEvents.Add(newEventId);
        _outgoingLinks.Clear();
        foreach (var kv in newOutgoingLinks)
            _outgoingLinks[kv.Key] = kv.Value;
        _incomingLinks.Clear();
        foreach (var kv in newIncomingLinks)
            _incomingLinks[kv.Key] = kv.Value;

        _nextSequence = newSequence;
        _idempotencyKeys[proposal.IdempotencyKey] = newEventId;
        _idempotencyPayloads[proposal.IdempotencyKey] = newPayload;
        _worldIdLocked = true;

        return EventProposalResult.AcceptedEvent(newEvent);
    }

    public IReadOnlyList<EventProposalResult> ProposeBatch(IReadOnlyList<EventProposal> proposals)
    {
        if (proposals == null)
            throw new ArgumentNullException(nameof(proposals));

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
            .Take(query.EffectiveLimit)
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

    public bool AnyNpcKnows(EventId id) => throw new NotSupportedException("Knowledge tracking not implemented in Stage 3A");

    public void MarkArchived(EventId originalId, EventId summaryId) => throw new NotSupportedException("Archival not implemented in Stage 3A");

    public EventId? GetSummaryFor(EventId archivedId) => throw new NotSupportedException("Archival not implemented in Stage 3A");

    private ValidationResult ValidateProposal(EventProposal proposal)
    {
        if (proposal == null)
            return ValidationResult.Invalid("Proposal cannot be null");

        if (!double.IsFinite(proposal.GameTimeSeconds))
            return ValidationResult.Invalid("GameTimeSeconds must be finite");

        if (!Enum.IsDefined(typeof(EventSignificance), proposal.Significance))
            return ValidationResult.Invalid("Invalid EventSignificance value");

        if (!Enum.IsDefined(typeof(EventCategory), proposal.Category))
            return ValidationResult.Invalid("Invalid EventCategory value");

        if (string.IsNullOrWhiteSpace(proposal.Summary))
            return ValidationResult.Invalid("Summary required");

        if (proposal.Participants == null)
            return ValidationResult.Invalid("Participants list cannot be null");

        if (proposal.Causes == null)
            return ValidationResult.Invalid("Causes list cannot be null");

        if (proposal.Enablers == null)
            return ValidationResult.Invalid("Enablers list cannot be null");

        if (proposal.Motivations == null)
            return ValidationResult.Invalid("Motivations list cannot be null");

        if (proposal.Triggers == null)
            return ValidationResult.Invalid("Triggers list cannot be null");

        if (proposal.StateChanges == null)
            return ValidationResult.Invalid("StateChanges list cannot be null");

        foreach (var link in proposal.Causes)
        {
            if (!_events.ContainsKey(link.TargetEventId))
                return ValidationResult.Invalid($"Causal link references non-existent event {link.TargetEventId}");

            if (!_events.TryGetValue(link.TargetEventId, out var targetEvent))
                return ValidationResult.Invalid($"Target event {link.TargetEventId} not found");

            if (link.IsTemporalCausal())
            {
                if (targetEvent.GameTimeSeconds > proposal.GameTimeSeconds)
                    return ValidationResult.Invalid($"Cause {link.TargetEventId} occurs after proposed event");

                if (targetEvent.GameTimeSeconds == proposal.GameTimeSeconds && targetEvent.SequenceIndex >= _timeOrderedEvents.Count)
                    return ValidationResult.Invalid($"Simultaneous cause has invalid sequence");
            }
        }
        foreach (var link in proposal.Enablers)
        {
            if (!_events.ContainsKey(link.TargetEventId))
                return ValidationResult.Invalid($"Enabler link references non-existent event {link.TargetEventId}");
        }
        foreach (var link in proposal.Motivations)
        {
            if (!_events.ContainsKey(link.TargetEventId))
                return ValidationResult.Invalid($"Motivation link references non-existent event {link.TargetEventId}");
        }
        foreach (var link in proposal.Triggers)
        {
            if (!_events.ContainsKey(link.TargetEventId))
                return ValidationResult.Invalid($"Trigger link references non-existent event {link.TargetEventId}");
        }

        foreach (var link in proposal.Causes)
        {
            if (!float.IsFinite(link.Confidence) || link.Confidence < 0f || link.Confidence > 1f)
                return ValidationResult.Invalid("Confidence must be a finite value in [0, 1]");
        }
        foreach (var link in proposal.Enablers)
        {
            if (!float.IsFinite(link.Confidence) || link.Confidence < 0f || link.Confidence > 1f)
                return ValidationResult.Invalid("Confidence must be a finite value in [0, 1]");
        }
        foreach (var link in proposal.Motivations)
        {
            if (!float.IsFinite(link.Confidence) || link.Confidence < 0f || link.Confidence > 1f)
                return ValidationResult.Invalid("Confidence must be a finite value in [0, 1]");
        }
        foreach (var link in proposal.Triggers)
        {
            if (!float.IsFinite(link.Confidence) || link.Confidence < 0f || link.Confidence > 1f)
                return ValidationResult.Invalid("Confidence must be a finite value in [0, 1]");
        }

        foreach (var participant in proposal.Participants)
        {
            if (!participant.Entity.IsValid)
                return ValidationResult.Invalid("Participant entity reference is invalid");
        }

        if (proposal.StateChanges != null)
        {
            foreach (var sc in proposal.StateChanges)
            {
                if (string.IsNullOrWhiteSpace(sc.TargetSystem))
                    return ValidationResult.Invalid("StateChange TargetSystem required");
                if (string.IsNullOrWhiteSpace(sc.PropertyPath))
                    return ValidationResult.Invalid("StateChange PropertyPath required");
                if (string.IsNullOrWhiteSpace(sc.EntityId))
                    return ValidationResult.Invalid("StateChange EntityId required");
            }
        }

        return ValidationResult.Valid();
    }

    /// <summary>
    /// Canonical, unambiguous JSON for a single element. Used as the sort key so that
    /// delimiter characters inside strings can never create ambiguous composite keys.
    /// </summary>
    private static string CanonicalJson<T>(T value) =>
        JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = false });

    private string GetProposalPayload(EventProposal proposal)
    {
        var obj = new
        {
            Significance = proposal.Significance.ToString(),
            Category = proposal.Category.ToString(),
            GameTimeSeconds = proposal.GameTimeSeconds.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            Summary = proposal.Summary,
            DetailedAccount = proposal.DetailedAccount,
            Participants = proposal.Participants
                .Select(p => new { p.Entity.Type, p.Entity.Id, p.Role, p.WasConscious })
                .OrderBy(CanonicalJson, StringComparer.Ordinal)
                .ToArray(),
            Causes = proposal.Causes
                .Select(l => new { l.TargetEventId, l.Type, l.Confidence, l.Reasoning })
                .OrderBy(CanonicalJson, StringComparer.Ordinal)
                .ToArray(),
            Enablers = proposal.Enablers
                .Select(l => new { l.TargetEventId, l.Type, l.Confidence, l.Reasoning })
                .OrderBy(CanonicalJson, StringComparer.Ordinal)
                .ToArray(),
            Motivations = proposal.Motivations
                .Select(l => new { l.TargetEventId, l.Type, l.Confidence, l.Reasoning })
                .OrderBy(CanonicalJson, StringComparer.Ordinal)
                .ToArray(),
            Triggers = proposal.Triggers
                .Select(l => new { l.TargetEventId, l.Type, l.Confidence, l.Reasoning })
                .OrderBy(CanonicalJson, StringComparer.Ordinal)
                .ToArray(),
            StateChanges = proposal.StateChanges
                .Select(s => new { s.TargetSystem, s.PropertyPath, s.EntityId, s.PreviousValueJson, s.NewValueJson, s.IsReversible })
                .OrderBy(CanonicalJson, StringComparer.Ordinal)
                .ToArray()
        };
        return CanonicalJson(obj);
    }

    private void AddLink(Dictionary<EventId, List<CausalLink>> dict, EventId key, CausalLink link)
    {
        if (!dict.TryGetValue(key, out var list))
        {
            list = new List<CausalLink>();
            dict[key] = list;
        }
        list.Add(link);
    }
}
