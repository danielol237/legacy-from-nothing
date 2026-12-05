using System;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class RegistrationDuringTickTests
{
    private sealed class RegisteringSystem : IWorldSystem
    {
        private readonly World _world;
        public int Order => 5;
        public RegisteringSystem(World world) => _world = world;
        public void Update(World world, double dt) =>
            _world.RegisterCausalHistory(new CausalHistorySystem(Guid.NewGuid()));
    }

    [Fact]
    public void RegisterCausalHistory_DuringTick_Throws()
    {
        var world = new World();
        world.RegisterSystem(new RegisteringSystem(world));

        var ex = Assert.Throws<InvalidOperationException>(() => world.Tick(1.0));
        Assert.Contains("Cannot register CausalHistory during active tick", ex.Message);

        // Ownership must remain unset and no CausalHistorySystem may be registered.
        Assert.Null(world.CausalHistory);
        Assert.DoesNotContain(world.SystemsForTest, s => s is CausalHistorySystem);
    }

    [Fact]
    public void RegisterCausalHistory_AfterTick_Succeeds()
    {
        var world = new World();
        world.Tick(1.0);

        var chg = new CausalHistorySystem(Guid.NewGuid());
        world.RegisterCausalHistory(chg);

        Assert.Same(chg, world.CausalHistory);
        Assert.Single(world.SystemsForTest);
    }

    [Fact]
    public void RegisterCausalHistory_Twice_Throws()
    {
        var world = new World();
        world.RegisterCausalHistory(new CausalHistorySystem(Guid.NewGuid()));

        Assert.Throws<InvalidOperationException>(
            () => world.RegisterCausalHistory(new CausalHistorySystem(Guid.NewGuid())));
    }
}
