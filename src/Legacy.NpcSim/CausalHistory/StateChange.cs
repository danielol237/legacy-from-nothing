namespace Legacy.NpcSim.CausalHistory;

/// <summary>Authoritative world state mutation caused by an event.</summary>
public readonly record struct StateChange
{
    public string TargetSystem { get; init; }
    public string PropertyPath { get; init; }
    public string EntityId { get; init; }
    public string PreviousValueJson { get; init; }
    public string NewValueJson { get; init; }
    public bool IsReversible { get; init; }
}
