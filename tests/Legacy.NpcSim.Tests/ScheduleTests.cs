using System.Text.Json;
using Legacy.NpcSim.Schedule;
using Xunit;

namespace Legacy.NpcSim.Tests;

public class ScheduleTests
{
    [Fact]
    public void DesiredActivityByTime()
    {
        var s = new NpcSchedule();
        s.DailyRoutine.Add(new ScheduleBlock { Activity = ActivityType.Sleep, StartSecondOfDay = 0, EndSecondOfDay = 28800 });
        Assert.Equal(ActivityType.Sleep, s.DesiredActivity(1000));
    }

    [Fact]
    public void InterruptPushesTask()
    {
        var s = new NpcSchedule();
        s.PushTask(ActivityType.Work);
        s.Interrupt(ActivityType.Eat);
        Assert.Equal(ActivityType.Eat, s.CurrentActivity());
    }

    [Fact]
    public void PopTask()
    {
        var s = new NpcSchedule();
        s.PushTask(ActivityType.Work);
        Assert.True(s.TryPopTask(out var a));
        Assert.Equal(ActivityType.Work, a);
    }

    [Fact]
    public void ActivityType_SerializesAsStringAndRoundTrips()
    {
        var block = new ScheduleBlock
        {
            Activity = ActivityType.Work,
            StartSecondOfDay = 28800,
            EndSecondOfDay = 57600
        };

        var json = JsonSerializer.Serialize(block);
        Assert.Contains("\"Activity\":\"Work\"", json);

        var restored = JsonSerializer.Deserialize<ScheduleBlock>(json);
        Assert.NotNull(restored);
        Assert.Equal(ActivityType.Work, restored.Activity);
    }
}
