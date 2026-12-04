namespace Legacy.NpcSim.Core;

/// <summary>
/// Deterministic simulation clock.
/// Game-time scale: 24 in-game hours = 1 real hour.
/// Game time is derived from real time to avoid accumulated drift.
/// </summary>
public sealed class WorldClock
{
    public const double GameSecondsPerRealSecond = 24.0;
    public const double GameSecondsPerRealHour = GameSecondsPerRealSecond * 3600.0;

    public double GameTimeSeconds => RealTimeSeconds * GameSecondsPerRealSecond;
    public double RealTimeSeconds { get; private set; }
    public double LastDeltaGameSeconds { get; private set; }

    public void Advance(double realDeltaSeconds)
    {
        if (!double.IsFinite(realDeltaSeconds))
            throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds), "Elapsed time must be finite.");
        if (realDeltaSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds), "Elapsed time cannot be negative.");

        var newReal = RealTimeSeconds + realDeltaSeconds;
        if (!double.IsFinite(newReal))
            throw new OverflowException("Elapsed time overflows the clock.");

        LastDeltaGameSeconds = realDeltaSeconds * GameSecondsPerRealSecond;
        RealTimeSeconds = newReal;
    }

    public static double RealToGameSeconds(double realSeconds)
    {
        if (!double.IsFinite(realSeconds) || realSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(realSeconds));
        return realSeconds * GameSecondsPerRealSecond;
    }

    public static double GameToRealSeconds(double gameSeconds)
    {
        if (!double.IsFinite(gameSeconds) || gameSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(gameSeconds));
        return gameSeconds / GameSecondsPerRealSecond;
    }

    /// <summary>Set clock to exact values (for save/load).</summary>
    public void SetTime(double realTimeSeconds)
    {
        if (!double.IsFinite(realTimeSeconds) || realTimeSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(realTimeSeconds));
        RealTimeSeconds = realTimeSeconds;
        LastDeltaGameSeconds = 0;
    }
}
