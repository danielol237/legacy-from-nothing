namespace Legacy.NpcSim.Core;

/// <summary>
/// Contract for a simulation subsystem. Systems are stateless w.r.t. themselves;
/// all state lives in <see cref="World"/>.
/// </summary>
public interface INpcSystem
{
    /// <summary>Stable ordering key; lower runs first.</summary>
    int Order { get; }

    /// <summary>Advance the system by <paramref name="deltaTime"/> seconds.</summary>
    void Update(World world, float deltaTime);
}
