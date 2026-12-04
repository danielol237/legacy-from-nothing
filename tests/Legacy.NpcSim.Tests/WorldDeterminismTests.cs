using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class WorldDeterminismTests
{
    private sealed class S : IWorldSystem
    {
        public int Order { get; }
        public int Id;
        public List<int> Log;
        public S(int order, int id, List<int> log) { Order = order; Id = id; Log = log; }
        public void Update(World w, double d) => Log.Add(Id);
    }

    [Fact]
    public void EqualOrderStableByRegistration()
    {
        var w = new World();
        var log = new List<int>();
        w.RegisterSystem(new S(1, 2, log));
        w.RegisterSystem(new S(1, 1, log));
        w.Tick(1);
        Assert.Equal(new[] { 2, 1 }, log);
    }

    [Fact]
    public void RegistrationDuringTickDeferred()
    {
        var w = new World();
        var log = new List<int>();
        var reg = new DeferredRegistrator(log);
        w.RegisterSystem(reg);
        w.Tick(1);
        // system registered during tick should run next tick
        Assert.DoesNotContain(99, log);
        w.Tick(1);
        Assert.Contains(99, log);
    }

    private sealed class DeferredRegistrator : IWorldSystem
    {
        public int Order => 0;
        private readonly List<int> _log;
        private World? _world;
        public DeferredRegistrator(List<int> log) => _log = log;
        public void Update(World w, double d)
        {
            _world ??= w;
            w.RegisterSystem(new LateSystem(_log));
        }
    }
    private sealed class LateSystem : IWorldSystem
    {
        public int Order => 0;
        private readonly List<int> _log;
        public LateSystem(List<int> log) => _log = log;
        public void Update(World w, double d) => _log.Add(99);
    }
}
