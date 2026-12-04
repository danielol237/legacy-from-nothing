namespace Legacy.NpcSim.Core;

/// <summary>
/// Deterministic simulation clock.
/// Game-time scale: 24 in-game hours = 1 real hour.
/// </summary>
public sealed class WorldClock
{
    /// <summary>In-game seconds elapsed per real second.</summary>
    public const double GameSecondsPerRealSecond = 24.0;

    /// <summary>In-game seconds elapsed per real hour.</summary>
    public const double GameSecondsPerRealHour = GameSecondsPerRealSecond * 3600.0;

    public double GameTimeSeconds { get; private set; }
    public double RealTimeSeconds { get; private set; }
    public double LastDeltaGameSeconds { get; private set; }

    public void Advance(double realDeltaSeconds)
    {
        if (realDeltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds));
        RealTimeSeconds += realDeltaSeconds;
        var gameDelta = realDeltaSeconds * GameSecondsPerRealSecond;
        LastDeltaGameSeconds = gameDelta;
        GameTimeSeconds += gameDelta;
    }

    public static double RealToGameSeconds(double realSeconds) => realSeconds * GameSecondsPerRealSecond;
    public static double GameToRealSeconds(double gameSeconds) => gameSeconds / GameSecondsPerRealSecond;
}
