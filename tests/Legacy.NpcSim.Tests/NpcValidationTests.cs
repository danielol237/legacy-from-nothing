using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class NpcValidationTests
{
    [Fact]
    public void EmptyIdInvalid()
    {
        Assert.False(new NpcId(Guid.Empty).IsValid);
    }

    [Fact]
    public void WorldRejectsInvalidTier()
    {
        var w = new World();
        var rec = new NpcRecord(new NpcIdentity(NpcId.New())) { Tier = (SimulationTier)999 };
        Assert.Throws<ArgumentException>(() => w.AddNpc(rec));
    }

    [Fact]
    public void WorldRejectsDuplicateId()
    {
        var w = new World();
        var id = NpcId.New();
        w.AddNpc(new NpcRecord(new NpcIdentity(id)));
        Assert.Throws<InvalidOperationException>(() => w.AddNpc(new NpcRecord(new NpcIdentity(id))));
    }
}
