using System;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class RegistrationDuringTickTests
{
    [Fact]
    public void RegisterCausalHistory_DuringTick_Throws()
    {
        var world = new World();
        var chg = new CausalHistorySystem(Guid.NewGuid());
        world.RegisterCausalHistory(chg);

        var exception = Assert.Throws<InvalidOperationException>(() =>
        {
            world.Tick(1.0);
            world.RegisterCausalHistory(new CausalHistorySystem(Guid.NewGuid()));
        });

        Assert.Contains("Cannot register CausalHistory during active tick", exception.Message);
    }
}
