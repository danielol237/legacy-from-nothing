using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Persistence;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class SaveLoadTests
{
    [Fact]
    public void RoundTrip()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            var doc = new SaveDocument { GameTimeSeconds = 100 };
            var npc = new SavedNpc { Id = NpcId.New().ToString(), GivenName = "A" };
            doc.Npcs.Add(npc);
            SaveLoadService.Save(tmp, doc);
            var loaded = SaveLoadService.TryLoad(tmp);
            Assert.NotNull(loaded);
            Assert.Equal(100, loaded!.GameTimeSeconds);
            Assert.Single(loaded.Npcs);
            Assert.Equal("A", loaded.Npcs[0].GivenName);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void InvalidFileReturnsNull()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmp, "{not json");
            Assert.Null(SaveLoadService.TryLoad(tmp));
        }
        finally { File.Delete(tmp); }
    }
}
