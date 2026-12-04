namespace Legacy.NpcSim.Schedule;

public enum ActivityType { Sleep, Work, Eat, Leisure, Social, Travel, Idle }

public sealed class ScheduleBlock
{
    public ActivityType Activity { get; set; }
    public int StartSecondOfDay { get; set; } // 0..86399
    public int EndSecondOfDay { get; set; }
    public bool Interruptible { get; set; } = true;
}
