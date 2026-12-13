using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class EventIdTests
{
    [Fact]
    public void Create_ValidWorldIdAndSequence_ReturnsValidId()
    {
        var worldId = Guid.NewGuid();
        var id = EventId.Create(worldId, 42);
        Assert.Equal(worldId, id.WorldId);
        Assert.Equal(42L, id.Sequence);
        Assert.True(id.IsValid);
    }

    [Fact]
    public void Empty_IsInvalid()
    {
        Assert.False(EventId.Empty.IsValid);
    }

    [Fact]
    public void CompareTo_OrdersByWorldIdThenSequence()
    {
        var w1 = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var w2 = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var id1 = EventId.Create(w1, 10);
        var id2 = EventId.Create(w1, 5);
        var id3 = EventId.Create(w2, 1);

        Assert.True(id2.CompareTo(id1) < 0); // same world, lower sequence
        Assert.True(id1.CompareTo(id3) < 0); // different world, w1 < w2 (guid comparison)
    }

    [Fact]
    public void ToString_FormatIsCorrect()
    {
        var worldId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var id = EventId.Create(worldId, 123);
        Assert.Equal("11111111-1111-1111-1111-111111111111:123", id.ToString());
    }
}
