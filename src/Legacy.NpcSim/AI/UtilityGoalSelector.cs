using System;
using System.Collections.Generic;
using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;

namespace Legacy.NpcSim.AI;

public static class UtilityGoalSelector
{
    public static Goal Select(NpcRecord npc)
    {
        var best = new Goal { Type = GoalType.Idle, Utility = 0f };
        // need urgency
        foreach (var kv in npc.Needs.All)
        {
            var n = kv.Value;
            float u = n.State == NeedState.Critical ? 3f : n.State == NeedState.Concerning ? 1.5f : 0.2f;
            // personality: neuroticism amplifies safety/social urgency
            if (kv.Key == NeedType.Safety) u *= 1f + npc.Personality.Neuroticism;
            if (kv.Key == NeedType.Social) u *= 1f + npc.Personality.Extraversion;
            if (u > best.Utility)
            {
                best = new Goal { Type = GoalType.SatisfyNeed, TargetNeed = kv.Key.ToString(), Utility = u };
            }
        }
        // schedule
        var schedU = 1.0f + (npc.Personality.Conscientiousness * 0.5f);
        if (schedU > best.Utility)
        {
            best = new Goal { Type = GoalType.FollowSchedule, Utility = schedU };
        }
        return best;
    }
}
