namespace Legacy.NpcSim.Core;

/// <summary>
/// Contract for a simulation subsystem. Systems are stateless w.r.t. themselves;
/// all state lives in <see cref="World"/>. Processing is deterministic and single-threaded.
/// </summary>
public interface IWorldSystem
{
    /// <summary>Stable ordering key; lower runs first.</summary>
    int Order { get; }

    /// <summary>Advance the system by real elapsed seconds (already converted as needed).</summary>
    void Update(World world, double realDeltaSeconds);
}
