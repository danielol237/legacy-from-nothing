using System;
using System.Collections.Generic;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Persistence;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.Social;

namespace Legacy.NpcSim.AI;

public sealed class AiComponent
{
    public Goal? CurrentGoal { get; set; }
    public List<PlanAction> CurrentPlan { get; } = new();
    public int PlanIndex { get; set; }
    public bool PlanFailed { get; set; }
    public SocialDecision? LastSocialDecision { get; set; }
    public SocialDecisionContext? LastSocialContext { get; set; }
    public double LastSocialEvaluationSimHours { get; set; } = double.NegativeInfinity;
    public long LastSocialMemoryRevision { get; set; } = -1;
    public SocialActionKind LastSocialAction { get; set; }
    public string? LastSocialActionTargetId { get; set; }
    public long SocialActionCount { get; set; }
    public SocialContactState LastSocialContactState { get; set; }
    public SocialIntent? LastSocialIntent { get; set; }
    public SocialOutcomeKind? LastSocialOutcome { get; set; }

    public bool HasPlan => PlanIndex < CurrentPlan.Count;

    public PlanAction? CurrentAction => HasPlan ? CurrentPlan[PlanIndex] : null;

    public void ClearPlan() { CurrentPlan.Clear(); PlanIndex = 0; }

    // Restore from saved state
    public void RestorePlan(List<SavedPlanAction> savedActions, int index, bool failed)
    {
        CurrentPlan.Clear();
        foreach (var a in savedActions)
        {
            CurrentPlan.Add(new PlanAction { Name = a.Name, Cost = a.Cost });
        }
        PlanIndex = Math.Clamp(index, 0, CurrentPlan.Count);
        PlanFailed = failed;
    }
}
