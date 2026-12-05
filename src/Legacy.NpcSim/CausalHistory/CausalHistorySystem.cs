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
    private readonly IEventBus? _eventBus;
    private int _processingIndex = 0;

    public ICausalGraph Graph => _graph;
    public IEventProducer Producer => _graph;

    public CausalHistorySystem(Guid worldId, IEventBus? eventBus = null)
    {
        _graph = new CausalGraph(worldId);
        _validator = new CausalValidator(_graph);
        _eventBus = eventBus;
    }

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
                // Preserve failed proposal for retry, continue with others
                failed.Add(proposal);
                if (_eventBus != null)
                {
                    _eventBus.Publish(new EventProposalRejected
                    {
                        IdempotencyKey = proposal.IdempotencyKey,
                        Reason = ValidationResult.Invalid($"Exception during processing: {ex.Message}")
                    });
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
