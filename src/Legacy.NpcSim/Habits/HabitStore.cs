namespace Legacy.NpcSim.Habits;

/// <summary>Small, contextual tendencies learned from repeated rewarded or unrewarded actions.</summary>
public sealed class Habit
{
    public string Action { get; internal set; } = string.Empty;
    public string Context { get; internal set; } = string.Empty;
    public float Strength { get; internal set; }
    public int Reinforcements { get; internal set; }
    public double LastUpdatedSimHours { get; internal set; }
}

public sealed class HabitStore
{
    private readonly Dictionary<string, Habit> _habits = new(StringComparer.Ordinal);
    public IEnumerable<Habit> All => _habits.Values;
    public int Count => _habits.Count;

    public float GetStrength(string action, string context, double nowSimHours = 0d)
    {
        if (!_habits.TryGetValue(Key(action, context), out var habit)) return 0f;
        double elapsed = Math.Max(0d, nowSimHours - habit.LastUpdatedSimHours);
        return habit.Strength * (float)Math.Pow(0.5d, elapsed / (24d * 30d));
    }

    /// <summary>Positive outcomes reinforce a tendency, negative outcomes weaken it.</summary>
    public void Observe(string action, string context, float outcome, double nowSimHours)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (!float.IsFinite(outcome) || outcome < -1f || outcome > 1f) throw new ArgumentOutOfRangeException(nameof(outcome));
        if (!double.IsFinite(nowSimHours) || nowSimHours < 0d) throw new ArgumentOutOfRangeException(nameof(nowSimHours));
        var key = Key(action, context);
        if (!_habits.TryGetValue(key, out var habit))
        {
            if (outcome <= 0.25f) return;
            habit = new Habit { Action = action, Context = context, LastUpdatedSimHours = nowSimHours };
            _habits.Add(key, habit);
        }
        float decayed = GetStrength(action, context, nowSimHours);
        habit.Strength = Math.Clamp(decayed + (outcome > 0f ? 0.10f * outcome : 0.16f * outcome), 0f, 1f);
        habit.Reinforcements++;
        habit.LastUpdatedSimHours = nowSimHours;
        if (habit.Strength < 0.03f) _habits.Remove(key);
    }

    public void Restore(string action, string context, float strength, int reinforcements, double lastUpdatedSimHours)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (!float.IsFinite(strength) || strength < 0f || strength > 1f || reinforcements < 0
            || !double.IsFinite(lastUpdatedSimHours) || lastUpdatedSimHours < 0d)
            throw new ArgumentOutOfRangeException(nameof(strength));
        var key = Key(action, context);
        if (!_habits.TryAdd(key, new Habit { Action = action, Context = context, Strength = strength,
            Reinforcements = reinforcements, LastUpdatedSimHours = lastUpdatedSimHours }))
            throw new InvalidOperationException("Duplicate habit key.");
    }

    public void Clear() => _habits.Clear();
    private static string Key(string action, string context) => $"{action}\u001f{context}";
}
