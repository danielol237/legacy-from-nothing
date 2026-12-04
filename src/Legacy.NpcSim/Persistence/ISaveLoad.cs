namespace Legacy.NpcSim.Persistence;

/// <summary>Contract for persistence. Implemented by a future orchestrator (Stage 2+).</summary>
public interface ISaveLoad
{
    SaveDocument BuildSnapshot();
    void ApplySnapshot(SaveDocument document);
}
