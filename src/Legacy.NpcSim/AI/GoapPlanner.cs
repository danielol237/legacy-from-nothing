using System;
using System.Collections.Generic;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.AI;

public static class GoapPlanner
{
    public static List<PlanAction> Plan(Goal goal, NpcRecord npc)
    {
        var plan = new List<PlanAction>();
        if (goal.Type == GoalType.SatisfyNeed)
        {
            plan.Add(new PlanAction { Name = "Satisfy_" + goal.TargetNeed, Cost = 1f });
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
}
