namespace Legacy.NpcSim.AI;

public enum GoalType { SatisfyNeed, FollowSchedule, Idle }

public sealed class Goal
{
    public GoalType Type { get; set; }
    public string TargetNeed { get; set; } = string.Empty;
    public float Utility { get; set; }
}
