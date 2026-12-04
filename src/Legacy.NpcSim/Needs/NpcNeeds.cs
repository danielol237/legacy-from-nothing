using System;
using System.Collections.Generic;

namespace Legacy.NpcSim.Needs;

public sealed class NpcNeeds
{
    private readonly Dictionary<NeedType, NeedStatus> _needs = new();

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
    }

    public IReadOnlyDictionary<NeedType, NeedStatus> All => _needs;

    public NeedStatus Get(NeedType t) => _needs[t];

    public void SetDecay(NeedType t, float perHour) => _needs[t].DecayPerGameHour = perHour;

    /// <summary>Apply elapsed game seconds. Interactions: low energy accelerates hunger/thirst slightly.</summary>
    public void Update(double gameDeltaSeconds)
    {
        var hours = gameDeltaSeconds / 3600.0;
        foreach (var n in _needs.Values)
        {
            var decay = n.DecayPerGameHour * (float)hours;
            // interaction: low energy slightly increases hunger/thirst decay
            if (n.Type == NeedType.Hunger || n.Type == NeedType.Thirst)
            {
                var energy = _needs[NeedType.Energy].Value;
                if (energy < 0.3f) decay *= 1.25f;
            }
            n.Value = Math.Clamp(n.Value - decay, 0f, 1f);
        }
        // purpose decays faster if social critical
        if (_needs[NeedType.Social].State == NeedState.Critical)
            _needs[NeedType.Purpose].Value = Math.Clamp(_needs[NeedType.Purpose].Value - 0.01f * (float)hours, 0f, 1f);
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
}
