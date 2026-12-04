using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.AI;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class EatingActionTests
{
    [Fact]
    public void EatAction_PreconditionTrue_WhenHungerCritical()
    {
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Hunger).Value = 0.1f; // Critical (< 0.2)
        var action = GoapPlanner.CreateEatAction();
        Assert.True(action.Precondition!(new World(), npc));
    }

    [Fact]
    public void EatAction_PreconditionFalse_WhenHungerNotCritical()
    {
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Hunger).Value = 0.5f; // Satisfied
        var action = GoapPlanner.CreateEatAction();
        Assert.False(action.Precondition!(new World(), npc));
    }

    [Fact]
    public void EatAction_Effect_RestoresHunger()
    {
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Hunger).Value = 0.1f;
        var action = GoapPlanner.CreateEatAction();
        action.Effect!(new World(), npc);
        Assert.Equal(0.7f, npc.Needs.Get(NeedType.Hunger).Value, 3); // 0.1 + 0.6 = 0.7
    }

    [Fact]
    public void EatAction_Effect_ClampsAt1()
    {
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Hunger).Value = 0.8f;
        var action = GoapPlanner.CreateEatAction();
        action.Effect!(new World(), npc);
        Assert.Equal(1f, npc.Needs.Get(NeedType.Hunger).Value, 3);
    }

    [Fact]
    public void DrinkAction_RestoresThirst()
    {
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Thirst).Value = 0.1f;
        var action = GoapPlanner.CreateDrinkAction();
        action.Effect!(new World(), npc);
        Assert.Equal(0.7f, npc.Needs.Get(NeedType.Thirst).Value, 3);
    }

    [Fact]
    public void SleepAction_RestoresEnergy()
    {
        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Needs.Get(NeedType.Energy).Value = 0.1f;
        var action = GoapPlanner.CreateSleepAction();
        action.Effect!(new World(), npc);
        Assert.Equal(0.6f, npc.Needs.Get(NeedType.Energy).Value, 3); // 0.1 + 0.5
    }
}
