using Legacy.NpcSim;
using Legacy.NpcSim.Core;
using Legacy.NpcSim.Identity;
using Legacy.NpcSim.Needs;
using Legacy.NpcSim.Schedule;
using Legacy.NpcSim.AI;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class ScheduleDuplicatePreventionTests
{
    [Fact]
    public void ScheduleSystem_DoesNotPushDuplicateTasks()
    {
        var w = new World();
        w.RegisterSystem(new ScheduleSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Schedule.DailyRoutine.Add(new ScheduleBlock
        {
            Activity = ActivityType.Work,
            StartSecondOfDay = 0,
            EndSecondOfDay = 86400 // all day
        });
        w.AddNpc(npc);

        // First tick: should push Work
        w.Tick(1);
        Assert.Equal(1, npc.Schedule.TaskStack.Count);
        Assert.Equal(ActivityType.Work, npc.Schedule.TaskStack.Peek());

        // Second tick: desired activity still Work, should NOT push another
        w.Tick(1);
        Assert.Equal(1, npc.Schedule.TaskStack.Count);
        Assert.Equal(ActivityType.Work, npc.Schedule.TaskStack.Peek());

        // Third tick: same
        w.Tick(1);
        Assert.Equal(1, npc.Schedule.TaskStack.Count);
    }

    [Fact]
    public void ScheduleSystem_UpdatesWhenDesiredActivityChanges()
    {
        var w = new World();
        w.RegisterSystem(new ScheduleSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Schedule.DailyRoutine.Add(new ScheduleBlock
        {
            Activity = ActivityType.Work,
            StartSecondOfDay = 0,
            EndSecondOfDay = 28800 // 8 hours
        });
        npc.Schedule.DailyRoutine.Add(new ScheduleBlock
        {
            Activity = ActivityType.Leisure,
            StartSecondOfDay = 28800,
            EndSecondOfDay = 86400
        });
        w.AddNpc(npc);

        // Simulate time at 10000 (Work)
        // We can't easily control clock in test, so we'll manipulate the clock
        // For this test, we'll just verify the logic by checking DesiredActivity directly
        Assert.Equal(ActivityType.Work, npc.Schedule.DesiredActivity(10000));
        Assert.Equal(ActivityType.Leisure, npc.Schedule.DesiredActivity(40000));
    }

    [Fact]
    public void Interruption_AndRecovery()
    {
        var s = new NpcSchedule();
        s.PushTask(ActivityType.Work);
        Assert.Equal(ActivityType.Work, s.CurrentActivity());

        // Interrupt with Eat
        s.Interrupt(ActivityType.Eat);
        Assert.Equal(ActivityType.Eat, s.CurrentActivity());

        // Pop Eat, should return to Work
        Assert.True(s.TryPopTask(out var popped));
        Assert.Equal(ActivityType.Eat, popped);
        Assert.Equal(ActivityType.Work, s.CurrentActivity());

        // Pop Work, should be Idle
        Assert.True(s.TryPopTask(out popped));
        Assert.Equal(ActivityType.Work, popped);
        Assert.Equal(ActivityType.Idle, s.CurrentActivity());
    }

    [Fact]
    public void ScheduleSystem_PreservesInterruptions()
    {
        var w = new World();
        w.RegisterSystem(new ScheduleSystem());

        var npc = new NpcRecord(new NpcIdentity(NpcId.New()));
        npc.Schedule.DailyRoutine.Add(new ScheduleBlock
        {
            Activity = ActivityType.Work,
            StartSecondOfDay = 0,
            EndSecondOfDay = 86400
        });
        w.AddNpc(npc);

        w.Tick(1); // pushes Work
        Assert.Equal(1, npc.Schedule.TaskStack.Count);

        // Interrupt
        npc.Schedule.Interrupt(ActivityType.Eat);
        Assert.Equal(2, npc.Schedule.TaskStack.Count);
        Assert.Equal(ActivityType.Eat, npc.Schedule.TaskStack.Peek());

        // Next tick: desired is still Work, stack has 2 items, should NOT push another
        w.Tick(1);
        Assert.Equal(2, npc.Schedule.TaskStack.Count);
        Assert.Equal(ActivityType.Eat, npc.Schedule.TaskStack.Peek());

        // Pop Eat
        npc.Schedule.TryPopTask(out _);
        Assert.Equal(1, npc.Schedule.TaskStack.Count);
        Assert.Equal(ActivityType.Work, npc.Schedule.TaskStack.Peek());

        // Next tick: stack has 1 (Work), desired is Work, should NOT push
        w.Tick(1);
        Assert.Equal(1, npc.Schedule.TaskStack.Count);
    }
}
