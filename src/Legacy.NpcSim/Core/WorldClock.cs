namespace Legacy.NpcSim.Core;

/// <summary>Deterministic simulation clock. Never uses wall-clock time.</summary>
public sealed class WorldClock
{
    public float Time { get; private set; }
    public float DeltaTime { get; private set; }

    public void Advance(float deltaTime)
    {
        DeltaTime = deltaTime;
        Time += deltaTime;
    }
}
