using System;
using System.Collections.Generic;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;

namespace Legacy.NpcSim.AI;

public static class GoapPlanner
{
    public static List<PlanAction> Plan(Goal goal, NpcRecord npc)
    {
        var plan = new List<PlanAction>();
        if (goal.Type == GoalType.SatisfyNeed)
        {
            switch (goal.TargetNeed)
            {
                case "Hunger":
                    plan.Add(CreateEatAction());
                    break;
                case "Thirst":
                    plan.Add(CreateDrinkAction());
                    break;
                case "Energy":
                    plan.Add(CreateSleepAction());
                    break;
                default:
                    plan.Add(new PlanAction { Name = "Satisfy_" + goal.TargetNeed, Cost = 1f });
                    break;
            }
        }
        else if (goal.Type == GoalType.FollowSchedule)
        {
            plan.Add(new PlanAction { Name = "FollowSchedule", Cost = 1f });
        }
        else
        {
            plan.Add(new PlanAction { Name = "Idle", Cost = 1f });
        }
        return plan;
    }

    public static PlanAction CreateEatAction()
    {
        return new PlanAction
        {
            Name = "Eat",
            Cost = 1f,
            Precondition = (world, npc) => npc.Needs.Get(NeedType.Hunger).State == NeedState.Critical,
            Effect = (world, npc) => npc.Needs.SatisfyHunger(0.6f)
        };
    }

    public static PlanAction CreateDrinkAction()
    {
        return new PlanAction
        {
            Name = "Drink",
            Cost = 1f,
            Precondition = (world, npc) => npc.Needs.Get(NeedType.Thirst).State == NeedState.Critical,
            Effect = (world, npc) => npc.Needs.SatisfyThirst(0.6f)
        };
    }

    public static PlanAction CreateSleepAction()
    {
        return new PlanAction
        {
            Name = "Sleep",
            Cost = 1f,
            Precondition = (world, npc) => npc.Needs.Get(NeedType.Energy).State == NeedState.Critical,
            Effect = (world, npc) => npc.Needs.RestoreEnergy(0.5f)
        };
    }
}
