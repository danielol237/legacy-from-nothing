using System;
using System.Collections.Generic;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;

namespace Legacy.NpcSim.AI;

public sealed class AiSystem : IWorldSystem
{
    public int Order => 30;

    public void Update(World world, double realDeltaSeconds)
    {
        foreach (var npc in world.Npcs)
        {
            if (npc.Tier >= SimulationTier.Distant) continue;

            // Ensure AI component is initialized
            npc.Ai ??= new AiComponent();

            // Goal selection
            var goal = UtilityGoalSelector.Select(npc);
            if (npc.Ai.CurrentGoal is null || npc.Ai.CurrentGoal.Type != goal.Type || npc.Ai.CurrentGoal.TargetNeed != goal.TargetNeed)
            {
                npc.Ai.CurrentGoal = goal;
                npc.Ai.ClearPlan();
                npc.Ai.PlanFailed = false;
                npc.Ai.CurrentPlan.AddRange(GoapPlanner.Plan(goal, npc));
            }

            // Execute current action
            if (npc.Ai.HasPlan)
            {
                var action = npc.Ai.CurrentAction!;
                bool ok = action.Precondition?.Invoke(world, npc) ?? true;
                if (!ok)
                {
                    npc.Ai.PlanFailed = true;
                    npc.Ai.ClearPlan();
                    // Replan next tick - don't clear goal, let selector reconsider
                    continue;
                }

                action.Effect?.Invoke(world, npc);
                npc.Ai.PlanIndex++;

                if (npc.Ai.PlanIndex >= npc.Ai.CurrentPlan.Count)
                {
                    npc.Ai.ClearPlan();
                    // Plan completed - goal satisfied, will select new goal next tick
                }
            }

            // Interruption: if a need becomes critical and we're not already addressing it, reconsider
            if (npc.Needs.OverallUrgency() >= 4f)
            {
                var newGoal = UtilityGoalSelector.Select(npc);
                if (npc.Ai.CurrentGoal?.Type != newGoal.Type || npc.Ai.CurrentGoal?.TargetNeed != newGoal.TargetNeed)
                {
                    npc.Ai.ClearPlan();
                    npc.Ai.CurrentGoal = newGoal;
                    npc.Ai.CurrentPlan.AddRange(GoapPlanner.Plan(newGoal, npc));
                }
            }
        }
    }
}
