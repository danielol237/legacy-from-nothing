using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.CausalHistory;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.AI;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class CausalHistorySystemTests
{
    [Fact]
    public void CausalHistorySystem_RunsAtOrder40()
    {
        var world = new World();
        world.RegisterSystem(new NeedSystem());      // Order 10
        world.RegisterSystem(new ScheduleSystem());  // Order 20
        world.RegisterSystem(new AiSystem());        // Order 30
        var chg = new CausalHistorySystem(Guid.NewGuid());
        world.RegisterSystem(chg);                   // Order 40

        var orders = new List<int>();
        foreach (var sys in world.SystemsForTest)
            orders.Add(sys.Order);

        Assert.Equal(new[] { 10, 20, 30, 40 }, orders);
    }

    [Fact]
    public void CausalHistorySystem_ProcessesProposalsFromOtherSystems()
    {
        var world = new World();
        var worldId = Guid.NewGuid();
        var chg = new CausalHistorySystem(worldId);
        world.RegisterSystem(new NeedSystem());
        world.RegisterSystem(new ScheduleSystem());
        world.RegisterSystem(new AiSystem());
        world.RegisterSystem(chg);

        var npc = new NpcRecord(new Identity.NpcIdentity(NpcId.New()));
        world.AddNpc(npc);

        // Simulate a system queuing a proposal during its Update
        chg.QueueProposal(new EventProposal
        {
            IdempotencyKey = "test:need_satisfied",
            Significance = EventSignificance.Notable,
            Category = EventCategory.Personal,
            GameTimeSeconds = world.Clock.GameTimeSeconds,
            Summary = "NPC ate food",
            Participants = new[]
            {
                new EventParticipant
                {
                    Entity = EntityReference.Npc(npc.Identity.Id),
                    Role = ParticipantRole.PrimaryActor,
                    WasConscious = true
                }
            }
        });

        // Tick the world - CHG should process at Order 40
        world.Tick(1.0);

        // Verify event was committed
        var events = chg.Graph.GetEventsInRange(0, double.MaxValue);
        Assert.Single(events);
        Assert.Equal("NPC ate food", events[0].Summary);
    }

    [Fact]
    public void CausalHistorySystem_RejectedProposal_PublishesEventProposalRejected()
    {
        var worldId = Guid.NewGuid();
        var eventBus = new TestEventBus();
        var chg = new CausalHistorySystem(worldId, eventBus);

        // Queue invalid proposal (missing idempotency key)
        chg.QueueProposal(new EventProposal
        {
            Significance = EventSignificance.Notable,
            Category = EventCategory.Social,
            GameTimeSeconds = 1000,
            Summary = "Invalid"
        });

        chg.Update(new World(), 1.0);

        Assert.Contains(eventBus.Published, e => e is EventProposalRejected);
        var rejected = (EventProposalRejected)eventBus.Published.First(e => e is EventProposalRejected);
        Assert.Contains("IdempotencyKey", rejected.Reason.ErrorMessage);
    }

    // Minimal test event bus
    private sealed class TestEventBus : IEventBus
    {
        public List<object> Published { get; } = new();
        public void Publish<TEvent>(TEvent evt) where TEvent : struct => Published.Add(evt!);
    }
}
