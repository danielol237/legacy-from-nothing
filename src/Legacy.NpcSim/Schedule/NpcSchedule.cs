using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.Schedule;

public sealed class NpcSchedule
{
    public List<ScheduleBlock> DailyRoutine { get; } = new();
    public Stack<ActivityType> TaskStack { get; } = new();

    public ActivityType CurrentActivity(DateTimeOffset? now = null) =>
        TaskStack.Count > 0 ? TaskStack.Peek() : ActivityType.Idle;

    public ActivityType DesiredActivity(int secondOfDay)
    {
        foreach (var b in DailyRoutine)
        {
            if (secondOfDay >= b.StartSecondOfDay && secondOfDay < b.EndSecondOfDay)
                return b.Activity;
        }
        return ActivityType.Idle;
    }

    public void PushTask(ActivityType a) => TaskStack.Push(a);
    public bool TryPopTask(out ActivityType a)
    {
        if (TaskStack.Count == 0) { a = ActivityType.Idle; return false; }
        a = TaskStack.Pop();
        return true;
    }

    public void Interrupt(ActivityType replacement)
    {
        // push replacement; original remains underneath
        TaskStack.Push(replacement);
    }

    // Clear all tasks (used on load)
    public void ClearTasks()
    {
        TaskStack.Clear();
    }

    // Set task stack from saved list (bottom to top order)
    public void SetTaskStack(IEnumerable<string> activities)
    {
        TaskStack.Clear();
        var list = new List<ActivityType>();
        foreach (var a in activities)
        {
            if (Enum.TryParse<ActivityType>(a, out var act))
                list.Add(act);
        }
        // The serialized list is bottom-to-top, so pushing in order restores the same top item.
        for (int i = 0; i < list.Count; i++)
            TaskStack.Push(list[i]);
    }
}
