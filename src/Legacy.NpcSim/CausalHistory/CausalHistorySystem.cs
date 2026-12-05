using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.CausalHistory;

/// <summary>Central authority for historical events and causal graph.
/// Runs at Order 40: after NeedSystem (10), ScheduleSystem (20), AiSystem (30).
/// Collects proposals from event-producing systems, validates and commits events,
/// then publishes HistoricalEventCommitted notifications.
/// </summary>
public sealed class CausalHistorySystem : IWorldSystem
{
    public int Order => 40;

    private readonly CausalGraph _graph;
    private readonly CausalValidator _validator;
    private readonly List<EventProposal> _pendingProposals = new();
    private readonly Dictionary<string, int> _failureCounts = new();
    private readonly List<DeadLetterEntry> _deadLetters = new();
    private readonly HashSet<string> _queuedProposals = new();
    private const int MaxRetries = 3;
    private readonly IEventBus? _eventBus;

    private sealed class DeadLetterEntry
    {
        public string Id { get; init; } = string.Empty;
        public EventProposal Proposal { get; init; } = default!;
        public int RetryCount { get; init; }
        public string LastError { get; init; } = string.Empty;
        public DateTimeOffset DeadLetteredAt { get; init; }
    }

    public ICausalGraph Graph => _graph;
    public IEventProducer Producer => _graph;
    public Guid WorldId => _graph.WorldId;
    public long NextSequence => _graph.GetNextSequence();

    public CausalHistorySystem(Guid worldId, IEventBus? eventBus = null)
    {
        _graph = new CausalGraph(worldId);
        _validator = new CausalValidator(_graph);
        _eventBus = eventBus;
    }

    public void RestoreWorldId(Guid worldId) => _graph.RestoreWorldId(worldId);
    public void RestoreNextSequence(long nextSequence) => _graph.SetNextSequence(nextSequence);

    public IReadOnlyList<DeadLetterEntry> DeadLetters => _deadLetters;

    public bool RetryDeadLetter(string id)
    {
        var entry = _deadLetters.FirstOrDefault(d => d.Id == id);
        if (entry == null)
            return false;
        _deadLetters.Remove(entry);
        _failureCounts[entry.Proposal.IdempotencyKey] = entry.RetryCount; // Preserve count
        if (_queuedProposals.Add(entry.Proposal.IdempotencyKey))
            _pendingProposals.Add(entry.Proposal);
        return true;
    }

    public void Update(World world, double realDeltaSeconds)
    {
        ProcessPendingProposals(world);
    }

    public void QueueProposal(EventProposal proposal)
    {
        if (proposal == null) throw new ArgumentNullException(nameof(proposal));
        if (_queuedProposals.Add(proposal.IdempotencyKey))
            _pendingProposals.Add(proposal);
    }

    private void ProcessPendingProposals(World world)
    {
        var failed = new List<EventProposal>();
        var i = 0;
        while (i < _pendingProposals.Count)
        {
            var proposal = _pendingProposals[i];
            try
            {
                var result = _graph.Propose(proposal);
                if (result.Accepted && result.CommittedEvent != null)
                {
                    // Success - clear failure count
                    _failureCounts.Remove(proposal.IdempotencyKey);
                    if (_eventBus != null)
                    {
                        _eventBus.Publish(new HistoricalEventCommitted
                        {
                            EventId = result.CommittedEvent.Id,
                            Significance = result.CommittedEvent.Significance,
                            GameTimeSeconds = result.CommittedEvent.GameTimeSeconds,
                            Category = result.CommittedEvent.Category
                        });
                    }
                }
                else if (!result.Accepted)
                {
                    // Rejected - do not retry
                    _failureCounts.Remove(proposal.IdempotencyKey);
                    if (_eventBus != null)
                    {
                        _eventBus.Publish(new EventProposalRejected
                        {
                            IdempotencyKey = proposal.IdempotencyKey,
                            Reason = result.Validation
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                // Increment failure count
                _failureCounts[proposal.IdempotencyKey] = _failureCounts.GetValueOrDefault(proposal.IdempotencyKey) + 1;
                var count = _failureCounts[proposal.IdempotencyKey];

                if (count >= MaxRetries)
                {
                    _deadLetters.Add(new DeadLetterEntry
                    {
                        Id = Guid.NewGuid().ToString(),
                        Proposal = proposal,
                        RetryCount = count,
                        LastError = ex.Message,
                        DeadLetteredAt = DateTimeOffset.UtcNow
                    });
                    _queuedProposals.Remove(proposal.IdempotencyKey);
                    if (_eventBus != null)
                    {
                        _eventBus.Publish(new EventProposalRejected
                        {
                            IdempotencyKey = proposal.IdempotencyKey,
                            Reason = ValidationResult.Invalid($"Max retries ({MaxRetries}) exceeded: {ex.Message}")
                        });
                    }
                }
                else
                {
                    // Preserve for retry
                    failed.Add(proposal);
                    if (_eventBus != null)
                    {
                        _eventBus.Publish(new EventProposalRejected
                        {
                            IdempotencyKey = proposal.IdempotencyKey,
                            Reason = ValidationResult.Invalid($"Attempt {count}/{MaxRetries} failed: {ex.Message}")
                        });
                    }
                }
            }
            i++;
        }

        // Remove successfully processed proposals (all except failed)
        _pendingProposals.Clear();
        foreach (var f in failed)
            _pendingProposals.Add(f);
        foreach (var p in _pendingProposals)
            _queuedProposals.Add(p.IdempotencyKey);
    }
}
