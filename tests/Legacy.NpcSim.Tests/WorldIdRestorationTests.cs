using System;
using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class WorldIdRestorationTests
{
    [Fact]
    public void RestoreWorldId_MatchingId_Succeeds()
    {
        var worldId = Guid.NewGuid();
        var graph = new CausalGraph(worldId);
        graph.RestoreWorldId(worldId); // Should not throw
        Assert.Equal(worldId, graph.WorldId);
    }

    [Fact]
    public void RestoreWorldId_DifferentId_Updates()
    {
        var worldId = Guid.NewGuid();
        var newId = Guid.NewGuid();
        var graph = new CausalGraph(worldId);
        graph.RestoreWorldId(newId);
        Assert.Equal(newId, graph.WorldId);
    }

    [Fact]
    public void RestoreWorldId_AfterLock_Throws()
    {
        var worldId = Guid.NewGuid();
        var graph = new CausalGraph(worldId);
        graph.LockWorldId();
        Assert.Throws<InvalidOperationException>(() => graph.RestoreWorldId(worldId));
    }

    [Fact]
    public void RestoreWorldId_EmptyId_Throws()
    {
        var graph = new CausalGraph(Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => graph.RestoreWorldId(Guid.Empty));
    }
}
