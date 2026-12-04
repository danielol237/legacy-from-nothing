namespace Legacy.NpcSim.CausalHistory;

/// <summary>Typed causal relationship between events.
/// Edges point FROM cause TO effect (cause → effect).
/// An event's Causes list contains links pointing to its causes.
/// </summary>
public enum CausalLinkType
{
    CausedBy,           // Direct causation: cause → effect
    EnabledBy,          // Necessary condition: enabler → effect
    MotivatedBy,        // Intentional: motive → action
    TriggeredBy,        // Immediate trigger: trigger → effect
    InferredFrom,       // Epistemic: evidence → belief
    ReportedBy,         // Social: telling → belief
    Contradicts         // Logical conflict between claims/accounts
}
