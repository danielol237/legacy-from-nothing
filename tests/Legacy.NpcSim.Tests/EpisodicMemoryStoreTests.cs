using Legacy.NpcSim.Memory;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class EpisodicMemoryStoreTests
{
    [Fact]
    public void SalienceUsesEmotionRelevanceRepetitionRecencyAndConsequences()
    {
        var low = new EpisodicMemory("low", "Routine encounter", MemoryProvenance.Experienced, 0, 0.1f, 0.1f);
        var high = new EpisodicMemory("high", "Life-changing encounter", MemoryProvenance.Experienced, 90, 0.9f, 0.9f, 12, 1f);

        Assert.True(MemorySalience.Calculate(high, 100) > MemorySalience.Calculate(low, 100));
    }

    [Fact]
    public void RecencyDecaysByConfiguredHalfLife()
    {
        var memory = new EpisodicMemory("event", "A remembered event", MemoryProvenance.Experienced, 0, 0, 0);

        float fresh = MemorySalience.Calculate(memory, 0, 24);
        float oneHalfLifeLater = MemorySalience.Calculate(memory, 24, 24);

        Assert.Equal(0.175f, fresh, 5);
        Assert.Equal(0.1f, oneHalfLifeLater, 5);
    }

    [Fact]
    public void CapacityEvictsLowestSalienceUnprotectedMemory()
    {
        var store = new EpisodicMemoryStore(2);
        store.Add(new EpisodicMemory("routine", "Routine", MemoryProvenance.Experienced, 0, 0.1f, 0.1f), 0);
        store.Add(new EpisodicMemory("meaningful", "Meaningful", MemoryProvenance.Experienced, 0, 0.8f, 0.8f, 4, 0.8f), 0);

        bool retained = store.Add(new EpisodicMemory("new", "New event", MemoryProvenance.Told, 1, 0.5f, 0.5f), 1);

        Assert.True(retained);
        Assert.DoesNotContain(store.Memories, memory => memory.Id == "routine");
        Assert.Contains(store.Memories, memory => memory.Id == "meaningful");
    }

    [Fact]
    public void ProtectedMemoriesCanExceedSoftCapacity()
    {
        var store = new EpisodicMemoryStore(1);
        store.Add(new EpisodicMemory("first", "Protected first", MemoryProvenance.Experienced, 0, 0.5f, 0.5f, protectedFromCapacityEviction: true), 0);

        bool retained = store.Add(new EpisodicMemory("second", "Protected second", MemoryProvenance.Told, 0, 0.2f, 0.2f, protectedFromCapacityEviction: true), 0);

        Assert.True(retained);
        Assert.Equal(2, store.Memories.Count);
    }

    [Fact]
    public void ProvenanceIsImmutableAcrossRecall()
    {
        var store = new EpisodicMemoryStore(2);
        store.Add(new EpisodicMemory("rumour", "A story from a neighbour", MemoryProvenance.Told, 1, 0.3f, 0.4f, 3), 1);

        Assert.Equal(MemoryProvenance.Told, Assert.Single(store.Recall(2, 1)).Provenance);
    }
}
