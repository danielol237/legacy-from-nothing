using System;
using Legacy.NpcSim.CausalHistory;
using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class WorldIdentityPersistenceTests
{
    [Fact]
    public void WorldId_StableAcrossSaveLoad()
    {
        var worldId = Guid.NewGuid();
        var graph1 = new CausalGraph(worldId);
        var savedWorldId = graph1.GetWorldId();
        var savedNext = graph1.GetNextSequence();

        var graph2 = new CausalGraph(savedWorldId);
        graph2.SetNextSequence(savedNext + 10); // Simulate load

        Assert.Equal(worldId, graph2.GetWorldId());
        Assert.Equal(savedNext + 10, graph2.GetNextSequence());
    }

    [Fact]
    public void Sequence_ContinuesAfterLoad()
    {
        var worldId = Guid.NewGuid();
        var g1 = new CausalGraph(worldId);
        g1.Propose(new EventProposal { IdempotencyKey = "a", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" });
        var next = g1.GetNextSequence();

        var g2 = new CausalGraph(worldId);
        g2.SetNextSequence(next);
        var r = g2.Propose(new EventProposal { IdempotencyKey = "b", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 2000, Summary = "B" });

        Assert.True(r.Accepted);
        Assert.Equal(next, r.CommittedEvent!.Id.Sequence);
    }

    [Fact]
    public void IdempotencyKeys_Restored()
    {
        var worldId = Guid.NewGuid();
        var g1 = new CausalGraph(worldId);
        var r1 = g1.Propose(new EventProposal { IdempotencyKey = "key", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" });
        var keys = g1.IdempotencyKeys;
        var payloads = g1.IdempotencyPayloads;

        var g2 = new CausalGraph(worldId);
        g2.RestoreIdempotencyKeys(keys);
        g2.RestoreIdempotencyPayloads(payloads);
        var r2 = g2.Propose(new EventProposal { IdempotencyKey = "key", Significance = EventSignificance.Notable, Category = EventCategory.Social, GameTimeSeconds = 1000, Summary = "A" });

        Assert.True(r2.WasDuplicate);
        Assert.Equal(r1.CommittedEvent!.Id, r2.DuplicateOf);
    }
}
