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
    private const int MaxRetries = 3;
    private readonly IEventBus? _eventBus;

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

    public void Update(World world, double realDeltaSeconds)
    {
        ProcessPendingProposals(world);
    }

    public void QueueProposal(EventProposal proposal)
    {
        if (proposal == null) throw new ArgumentNullException(nameof(proposal));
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
                    // Max retries exceeded - move to dead letter (remove from queue but log)
                    if (_eventBus != null)
                    {
                        _eventBus.Publish(new EventProposalRejected
                        {
                            IdempotencyKey = proposal.IdempotencyKey,
                            Reason = ValidationResult.Invalid($"Max retries ({MaxRetries}) exceeded: {ex.Message}")
                        });
                    }
                    // Do not add to failed list - effectively dead-lettered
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
    }
}
