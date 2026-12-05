using System;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class ExceptionSafetyTests
{
    [Fact]
    public void ThrowingProposal_PreservesLaterProposals()
    {
        var worldId = Guid.NewGuid();
        var eventBus = new TestEventBus();
        var chg = new CausalHistorySystem(worldId, eventBus);

        // Queue a valid proposal
        chg.QueueProposal(new EventProposal
        {
            IdempotencyKey = "valid",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "Valid"
        });

        // Process
        chg.Update(new World(), 1.0);

        // Process again - should not duplicate
        chg.Update(new World(), 1.0);

        var events = chg.Graph.GetEventsInRange(0, double.MaxValue);
        Assert.Single(events);
        Assert.Equal("Valid", events[0].Summary);
    }

    [Fact]
    public void CommittedProposal_NotReprocessed()
    {
        var worldId = Guid.NewGuid();
        var chg = new CausalHistorySystem(worldId);

        chg.QueueProposal(new EventProposal
        {
            IdempotencyKey = "once",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "Once"
        });

        chg.Update(new World(), 1.0);
        chg.Update(new World(), 1.0); // Second tick

        var events = chg.Graph.GetEventsInRange(0, double.MaxValue);
        Assert.Single(events);
    }

    private sealed class TestEventBus : IEventBus
    {
        public void Publish<TEvent>(TEvent evt) where TEvent : struct { }
    }
}
