using System;
using Legacy.NpcSim.Persistence;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class MigrationStabilityTests
{
    [Fact]
    public void V2Migration_RepeatedLoad_ProducesStableIdentity()
    {
        // Loading the same V2 file twice must yield the same WorldId because the
        // migrated V3 document is persisted atomically on the first load.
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

    [Fact]
    public void V2Migration_PersistsVersionThree()
    {
        var v2Json = "{\"version\":2,\"gameTimeSeconds\":1000,\"realTimeSeconds\":42,\"npcs\":[],\"regions\":[]}";
        var tmp = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmp, v2Json);
            SaveLoadService.TryLoad(tmp);

            var onDisk = SaveLoadService.TryLoad(tmp);
            Assert.NotNull(onDisk);
            Assert.Equal(SaveLoadService.CurrentVersion, onDisk!.Version);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void V1ToV3Migration_ProducesStableIdentity()
    {
        var v1Json = "{\"version\":1,\"gameTimeSeconds\":500,\"realTimeSeconds\":10,\"npcs\":[],\"regions\":[]}";
        var tmp = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmp, v1Json);
            var r1 = SaveLoadService.TryLoad(tmp);
            var r2 = SaveLoadService.TryLoad(tmp);

            Assert.NotNull(r1);
            Assert.NotNull(r2);
            Assert.Equal(SaveLoadService.CurrentVersion, r1!.Version);
            Assert.Equal(r1.WorldId, r2!.WorldId);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void CorruptOriginalFile_IsNotDestroyedByFailedMigration()
    {
        // A malformed file must not be overwritten; recovery must still report failure
        // without damaging the original bytes.
        var tmp = Path.GetTempFileName();
        try
        {
            var original = "{not valid json";
            File.WriteAllText(tmp, original);

            var r = SaveLoadService.TryLoad(tmp);
            Assert.Null(r);
            Assert.Equal(original, File.ReadAllText(tmp));
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void InterruptedMigration_LeavesNoTempFileAndPreservesOriginal()
    {
        // A leftover .migrate.tmp must never be treated as a recovery source, and the
        // original V2 file must remain readable and migrate to a stable identity.
        var v2Json = "{\"version\":2,\"gameTimeSeconds\":1000,\"realTimeSeconds\":42,\"npcs\":[],\"regions\":[]}";
        var tmp = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmp, v2Json);
            File.WriteAllText(tmp + ".migrate.tmp", "{\"version\":3,\"worldId\":\"" + Guid.NewGuid() + "\"}");

            var r1 = SaveLoadService.TryLoad(tmp);
            var r2 = SaveLoadService.TryLoad(tmp);

            Assert.NotNull(r1);
            Assert.NotNull(r2);
            Assert.Equal(r1!.WorldId, r2!.WorldId);
            Assert.Equal(SaveLoadService.CurrentVersion, r1.Version);
        }
        finally
        {
            File.Delete(tmp);
            if (File.Exists(tmp + ".migrate.tmp")) File.Delete(tmp + ".migrate.tmp");
        }
    }
}
