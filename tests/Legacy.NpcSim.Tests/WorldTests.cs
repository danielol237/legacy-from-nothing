using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class WorldTests
{
    private sealed class OrderSystem : IWorldSystem
    {
        public int Order { get; }
        public List<int> Log;
        public int Id;
        public OrderSystem(int order, List<int> log, int id) { Order = order; Log = log; Id = id; }
        public void Update(World world, double realDeltaSeconds) => Log.Add(Id);
    }

    [Fact]
    public void SystemsRunInOrder()
    {
        var world = new World();
        var log = new List<int>();
        world.RegisterSystem(new OrderSystem(2, log, 2));
        world.RegisterSystem(new OrderSystem(1, log, 1));
        world.Tick(1.0);
        Assert.Equal(new[] { 1, 2 }, log);
    }

    [Fact]
    public void DuplicateNpcIdThrows()
    {
        var world = new World();
        var id = NpcId.New();
        world.AddNpc(new NpcRecord(new Identity.NpcIdentity(id)));
        Assert.Throws<InvalidOperationException>(() => world.AddNpc(new NpcRecord(new Identity.NpcIdentity(id))));
    }
}
