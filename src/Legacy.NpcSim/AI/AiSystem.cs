using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.AI;

public sealed class AiSystem : IWorldSystem
{
    public int Order => 30;

    public void Update(World world, double realDeltaSeconds)
    {
        foreach (var npc in world.Npcs)
        {
            if (npc.Tier >= SimulationTier.Distant) continue;
            // goal selection
            var goal = UtilityGoalSelector.Select(npc);
            if (npc.Ai.CurrentGoal is null || npc.Ai.CurrentGoal.Type != goal.Type || npc.Ai.CurrentGoal.TargetNeed != goal.TargetNeed)
            {
                npc.Ai.CurrentGoal = goal;
                npc.Ai.ClearPlan();
                npc.Ai.CurrentPlan.AddRange(GoapPlanner.Plan(goal, npc));
            }
            // execute current action
            if (npc.Ai.HasPlan)
            {
                var action = npc.Ai.CurrentAction!;
                bool ok = action.Precondition?.Invoke(world, npc) ?? true;
                if (!ok)
                {
                    npc.Ai.PlanFailed = true;
                    npc.Ai.ClearPlan();
                    // replan next tick
                    continue;
                }
                action.Effect?.Invoke(world, npc);
                npc.Ai.PlanIndex++;
                if (npc.Ai.PlanIndex >= npc.Ai.CurrentPlan.Count)
                {
                    npc.Ai.ClearPlan();
                }
            }
            // interruption example: if a need becomes critical, clear plan to reconsider
            if (npc.Needs.OverallUrgency() >= 4f)
            {
                npc.Ai.ClearPlan();
                npc.Ai.CurrentGoal = UtilityGoalSelector.Select(npc);
                npc.Ai.CurrentPlan.AddRange(GoapPlanner.Plan(npc.Ai.CurrentGoal, npc));
            }
        }
    }
}
