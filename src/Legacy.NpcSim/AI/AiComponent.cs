using System;
using System.Collections.Generic;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;

namespace Legacy.NpcSim.AI;

public sealed class AiComponent
{
    public Goal? CurrentGoal { get; set; }
    public List<PlanAction> CurrentPlan { get; } = new();
    public int PlanIndex { get; set; }
    public bool PlanFailed { get; set; }

    public bool HasPlan => PlanIndex < CurrentPlan.Count;

    public PlanAction? CurrentAction => HasPlan ? CurrentPlan[PlanIndex] : null;

    public void ClearPlan() { CurrentPlan.Clear(); PlanIndex = 0; PlanFailed = false; }
}
