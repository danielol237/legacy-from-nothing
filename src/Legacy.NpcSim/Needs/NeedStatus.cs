using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.Needs;

public enum NeedType { Hunger, Thirst, Energy, Hygiene, Social, Safety, Purpose }

public enum NeedState { Satisfied, Concerning, Critical }

public sealed class NeedStatus
{
    public NeedType Type { get; }
    public float Value { get; set; } // 0..1, 1 = fully satisfied
    public float DecayPerGameHour { get; set; }
    public float CriticalThreshold { get; set; } = 0.2f;
    public float ConcerningThreshold { get; set; } = 0.4f;

    public NeedStatus(NeedType type, float value, float decayPerGameHour)
    {
        Type = type; Value = Math.Clamp(value, 0f, 1f); DecayPerGameHour = decayPerGameHour;
    }

    public NeedState State =>
        Value <= CriticalThreshold ? NeedState.Critical :
        Value <= ConcerningThreshold ? NeedState.Concerning : NeedState.Satisfied;
}
