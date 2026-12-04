using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class NpcIdTests
{
    [Fact]
    public void NewIdsAreUnique()
    {
        Assert.NotEqual(NpcId.New(), NpcId.New());
    }

    [Fact]
    public void RoundTripParse()
    {
        var id = NpcId.New();
        Assert.True(NpcId.TryParse(id.ToString(), out var parsed));
        Assert.Equal(id, parsed);
    }
}
