namespace Legacy.NpcSim.Core;

/// <summary>
/// Deterministic event bus contract (implementation deferred to later stage).
/// </summary>
public interface IEventBus
{
    void Publish<TEvent>(TEvent evt) where TEvent : struct;
}
