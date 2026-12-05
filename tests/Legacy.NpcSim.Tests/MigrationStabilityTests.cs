using System;
using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class MigrationStabilityTests
{
    [Fact]
    public void V2Migration_RepeatedLoad_ProducesStableIdentity()
    {
        // This test verifies that loading the same V2 file twice produces the same WorldId
        // because migration persists the result back to disk
        var v2Json = "{\"version\":2,\"gameTimeSeconds\":1000,\"realTimeSeconds\":42,\"npcs\":[],\"regions\":[]}";
        var tmp = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmp, v2Json);
            var r1 = SaveLoadService.TryLoad(tmp);
            Assert.NotNull(r1);
            var worldId1 = r1!.WorldId;

            var r2 = SaveLoadService.TryLoad(tmp);
            Assert.NotNull(r2);
            var worldId2 = r2!.WorldId;

            Assert.Equal(worldId1, worldId2);
            Assert.NotEqual(Guid.Empty, worldId1);
        }
        finally { File.Delete(tmp); }
    }
}
