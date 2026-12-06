using Legacy.NpcSim.Core;
using Legacy.NpcSim.Persistence;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class SaveLoadEdgeTests
{
    [Fact]
    public void MissingFileStatus()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "nope_" + Guid.NewGuid() + ".json");
        var r = SaveLoadService.TryLoad(tmp, out var status);
            Assert.Equal(LoadStatus.MissingFile, status);
            Assert.Null(r.Document);
    }

    [Fact]
    public void CorruptFileStatus()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmp, "{not json");
            var r = SaveLoadService.TryLoad(tmp, out var status);
            Assert.Equal(LoadStatus.CorruptFile, status);
            Assert.Null(r.Document);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void UnsupportedVersionStatus()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmp, "{\"version\":999}");
            var r = SaveLoadService.TryLoad(tmp, out var status);
            Assert.Equal(LoadStatus.UnsupportedVersion, status);
            Assert.Null(r.Document);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void DuplicateIdRejected()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            var id = NpcId.New().ToString();
            var doc = new SaveDocument();
            doc.Npcs.Add(new SavedNpc { Id = id });
            doc.Npcs.Add(new SavedNpc { Id = id });
            SaveLoadService.Save(tmp, doc);
            var r = SaveLoadService.TryLoad(tmp, out var status);
            Assert.Equal(LoadStatus.InvalidDocument, status);
            Assert.Null(r.Document);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void NullCollectionsHandled()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmp, "{\"version\":1,\"npcs\":null,\"regions\":null}");
            var r = SaveLoadService.TryLoad(tmp, out var status);
            Assert.Equal(LoadStatus.Success, status);
            Assert.NotNull(r);
            Assert.Empty(r!.Document!.Npcs);
            Assert.Empty(r.Document.Regions);
        }
        finally { File.Delete(tmp); }
    }
}
