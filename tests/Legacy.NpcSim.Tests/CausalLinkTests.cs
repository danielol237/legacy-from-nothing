using Legacy.NpcSim.CausalHistory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class CausalLinkTests
{
    [Fact]
    public void CausedBy_CreatesCorrectLink()
    {
        var cause = EventId.Create(Guid.NewGuid(), 1);
        var link = CausalLink.CausedBy(cause, 0.9f, "direct cause");
        Assert.Equal(cause, link.TargetEventId);
        Assert.Equal(CausalLinkType.CausedBy, link.Type);
        Assert.Equal(0.9f, link.Confidence);
        Assert.Equal("direct cause", link.Reasoning);
        Assert.True(link.IsTemporalCausal());
        Assert.True(link.IsCausal());
    }

    [Fact]
    public void EnabledBy_CreatesCorrectLink()
    {
        var enabler = EventId.Create(Guid.NewGuid(), 2);
        var link = CausalLink.EnabledBy(enabler);
        Assert.Equal(enabler, link.TargetEventId);
        Assert.Equal(CausalLinkType.EnabledBy, link.Type);
        Assert.Equal(1f, link.Confidence);
        Assert.True(link.IsTemporalCausal());
    }

    [Fact]
    public void Contradicts_CreatesCorrectLink()
    {
        var other = EventId.Create(Guid.NewGuid(), 3);
        var link = CausalLink.Contradicts(other, "conflicting accounts");
        Assert.Equal(other, link.TargetEventId);
        Assert.Equal(CausalLinkType.Contradicts, link.Type);
        Assert.Equal(1f, link.Confidence);
        Assert.False(link.IsTemporalCausal());
        Assert.False(link.IsCausal());
    }
}
