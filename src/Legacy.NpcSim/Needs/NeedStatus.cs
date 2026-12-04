using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.Needs;

public enum NeedType { Hunger, Thirst, Energy, Hygiene, Social, Safety, Purpose }

public enum NeedState { Satisfied, Concerning, Critical }

public sealed class NeedStatus
{
    public NeedType Type { get; }
    public float Value { get; set; } // 0..1, 1 = fully satisfied
    public float DecayPerGameHour { get; set; }
    public float CriticalThreshold { get; private set; } = 0.2f;
    public float ConcerningThreshold { get; private set; } = 0.4f;

    public NeedStatus(NeedType type, float value, float decayPerGameHour)
    {
        Type = type;
        Value = Math.Clamp(value, 0f, 1f);
        DecayPerGameHour = Math.Max(0f, decayPerGameHour);
    }

    public void SetThresholds(float critical, float concerning)
    {
        if (critical < 0f || critical > 1f || concerning < 0f || concerning > 1f || critical > concerning)
            throw new ArgumentException("Invalid thresholds: 0 <= critical <= concerning <= 1");
        CriticalThreshold = critical;
        ConcerningThreshold = concerning;
    }

    public NeedState State =>
        Value <= CriticalThreshold ? NeedState.Critical :
        Value <= ConcerningThreshold ? NeedState.Concerning : NeedState.Satisfied;
}
