using Legacy.NpcSim.CausalHistory;
using Legacy.NpcSim.Core;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class HistoricalEventTests
{
    [Fact]
    public void Builder_CreatesValidEvent()
    {
        var worldId = Guid.NewGuid();
        var id = EventId.Create(worldId, 1);
        var evt = new HistoricalEvent.Builder()
            .WithId(id)
            .WithSignificance(EventSignificance.Notable)
            .WithCategory(EventCategory.Social)
            .WithTime(1000.0, 0)
            .WithSummary("Test event")
            .AddParticipant(new EventParticipant
            {
                Entity = EntityReference.Npc(NpcId.New()),
                Role = ParticipantRole.PrimaryActor,
                WasConscious = true
            })
            .Build();

        Assert.Equal(id, evt.Id);
        Assert.Equal(EventSignificance.Notable, evt.Significance);
        Assert.Equal(EventCategory.Social, evt.Category);
        Assert.Equal(1000.0, evt.GameTimeSeconds);
        Assert.Equal(0, evt.SequenceIndex);
        Assert.Single(evt.Participants);
        Assert.Equal("Test event", evt.Summary);
        Assert.True(evt.IsVerified);
    }

    [Fact]
    public void Builder_InvalidId_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new HistoricalEvent.Builder()
                .WithId(EventId.Empty)
                .WithSummary("Test")
                .Build());
    }

    [Fact]
    public void Builder_MissingSummary_Throws()
    {
        var id = EventId.Create(Guid.NewGuid(), 1);
        Assert.Throws<InvalidOperationException>(() =>
            new HistoricalEvent.Builder()
                .WithId(id)
                .Build());
    }
}
