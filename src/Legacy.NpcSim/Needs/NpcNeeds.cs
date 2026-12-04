using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.Needs;

public sealed class NpcNeeds
{
    private readonly Dictionary<NeedType, NeedStatus> _needs = new();

    private float _lowEnergyHungerThirstMultiplier = 1.25f;
    private float _lowEnergyThreshold = 0.3f;
    private float _criticalSocialPurposeDecayPerHour = 0.01f;

    // Configurable interaction multipliers
    public float LowEnergyHungerThirstMultiplier
    {
        get => _lowEnergyHungerThirstMultiplier;
        set => _lowEnergyHungerThirstMultiplier = Math.Max(0f, value);
    }

    public float LowEnergyThreshold
    {
        get => _lowEnergyThreshold;
        set => _lowEnergyThreshold = Math.Clamp(value, 0f, 1f);
    }

    public float CriticalSocialPurposeDecayPerHour
    {
        get => _criticalSocialPurposeDecayPerHour;
        set => _criticalSocialPurposeDecayPerHour = Math.Max(0f, value);
    }

    public NpcNeeds()
    {
        // configurable defaults; nonlinear via thresholds
        _needs[NeedType.Hunger] = new NeedStatus(NeedType.Hunger, 1f, 0.08f);
        _needs[NeedType.Thirst] = new NeedStatus(NeedType.Thirst, 1f, 0.12f);
        _needs[NeedType.Energy] = new NeedStatus(NeedType.Energy, 1f, 0.06f);
        _needs[NeedType.Hygiene] = new NeedStatus(NeedType.Hygiene, 1f, 0.03f);
        _needs[NeedType.Social] = new NeedStatus(NeedType.Social, 1f, 0.05f);
        _needs[NeedType.Safety] = new NeedStatus(NeedType.Safety, 1f, 0.02f);
        _needs[NeedType.Purpose] = new NeedStatus(NeedType.Purpose, 1f, 0.04f);

        // apply thresholds to all
        foreach (var n in _needs.Values)
        {
            n.SetThresholds(0.2f, 0.4f);
        }
    }

    public IReadOnlyDictionary<NeedType, NeedStatus> All => _needs;

    public NeedStatus Get(NeedType t) => _needs[t];

    public void SetDecay(NeedType t, float perHour) => _needs[t].DecayPerGameHour = Math.Max(0f, perHour);

    /// <summary>Apply elapsed game seconds. Interactions: low energy accelerates hunger/thirst slightly.</summary>
    public void Update(double gameDeltaSeconds)
    {
        if (!double.IsFinite(gameDeltaSeconds) || gameDeltaSeconds < 0) return;
        var hours = gameDeltaSeconds / 3600.0;
        if (hours <= 0) return;

        foreach (var n in _needs.Values)
        {
            var decay = n.DecayPerGameHour * (float)hours;
            // interaction: low energy slightly increases hunger/thirst decay
            if ((n.Type == NeedType.Hunger || n.Type == NeedType.Thirst) && _needs[NeedType.Energy].Value < LowEnergyThreshold)
            {
                decay *= LowEnergyHungerThirstMultiplier;
            }
            n.Value = Math.Clamp(n.Value - decay, 0f, 1f);
        }
        // purpose decays faster if social critical
        if (_needs[NeedType.Social].State == NeedState.Critical)
        {
            var extra = CriticalSocialPurposeDecayPerHour * (float)hours;
            _needs[NeedType.Purpose].Value = Math.Clamp(_needs[NeedType.Purpose].Value - extra, 0f, 1f);
        }
    }

    public float OverallUrgency()
    {
        float u = 0;
        foreach (var n in _needs.Values)
        {
            if (n.State == NeedState.Critical) u += 2f;
            else if (n.State == NeedState.Concerning) u += 1f;
        }
        return u;
    }

    // Satisfaction actions
    public void SatisfyHunger(float amount) => _needs[NeedType.Hunger].Value = Math.Clamp(_needs[NeedType.Hunger].Value + amount, 0f, 1f);
    public void SatisfyThirst(float amount) => _needs[NeedType.Thirst].Value = Math.Clamp(_needs[NeedType.Thirst].Value + amount, 0f, 1f);
    public void RestoreEnergy(float amount) => _needs[NeedType.Energy].Value = Math.Clamp(_needs[NeedType.Energy].Value + amount, 0f, 1f);
}
