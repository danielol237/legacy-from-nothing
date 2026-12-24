using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Social;

const int iterations = 200;
var results = new List<BenchmarkResult>();
foreach (int population in new[] { 100, 500, 1000 })
{
    var world = new World();
    for (int i = 0; i < population; i++)
    {
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()))
        {
            Position = new Vector2((i % 100) * 10f, (i / 100) * 10f),
            LocationId = "benchmark-grid"
        };
        world.AddNpc(npc);
    }
    var discovery = new SocialEncounterSystem();
    world.RegisterSystem(discovery);
    world.Tick(5d);
    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
    long heapBefore = GC.GetTotalMemory(false);
    long workingSetBefore = Process.GetCurrentProcess().WorkingSet64;
    long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
    var timer = Stopwatch.StartNew();
    for (int i = 0; i < iterations; i++) world.Tick(0.05d);
    timer.Stop();
    long allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    long heapAfter = GC.GetTotalMemory(true);
    long workingSetAfter = Process.GetCurrentProcess().WorkingSet64;
    results.Add(new BenchmarkResult(population, iterations, timer.Elapsed.TotalMilliseconds,
        timer.Elapsed.TotalMilliseconds * 1000d / iterations, allocated, heapAfter - heapBefore,
        workingSetBefore, workingSetAfter,
        discovery.RetainedCellCount));
}

string json = JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true });
Console.WriteLine(json);

internal sealed record BenchmarkResult(int Population, int Ticks, double ElapsedMilliseconds,
    double MeanMicrosecondsPerTick, long AllocatedBytes, long RetainedHeapDeltaBytes,
    long WorkingSetBeforeBytes, long WorkingSetAfterBytes, int RetainedSpatialCells);
