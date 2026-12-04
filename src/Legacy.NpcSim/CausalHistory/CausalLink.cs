namespace Legacy.NpcSim.CausalHistory;

/// <summary>Directed, typed edge in the causal graph. Source event (containing this link) → TargetEventId (the cause/enabler/motive).</summary>
public readonly record struct CausalLink
{
    public EventId TargetEventId { get; init; }
    public CausalLinkType Type { get; init; }
    public float Confidence { get; init; }
    public string? Reasoning { get; init; }

    public static CausalLink CausedBy(EventId cause, float confidence = 1f, string? reasoning = null)
        => new() { TargetEventId = cause, Type = CausalLinkType.CausedBy, Confidence = confidence, Reasoning = reasoning };

    public static CausalLink EnabledBy(EventId enabler, float confidence = 1f, string? reasoning = null)
        => new() { TargetEventId = enabler, Type = CausalLinkType.EnabledBy, Confidence = confidence, Reasoning = reasoning };

    public static CausalLink MotivatedBy(EventId motive, float confidence = 1f, string? reasoning = null)
        => new() { TargetEventId = motive, Type = CausalLinkType.MotivatedBy, Confidence = confidence, Reasoning = reasoning };

    public static CausalLink TriggeredBy(EventId trigger, float confidence = 1f, string? reasoning = null)
        => new() { TargetEventId = trigger, Type = CausalLinkType.TriggeredBy, Confidence = confidence, Reasoning = reasoning };

    public static CausalLink InferredFrom(EventId evidence, float confidence = 1f, string? reasoning = null)
        => new() { TargetEventId = evidence, Type = CausalLinkType.InferredFrom, Confidence = confidence, Reasoning = reasoning };

    public static CausalLink ReportedBy(EventId tellingEvent, float confidence = 1f, string? reasoning = null)
        => new() { TargetEventId = tellingEvent, Type = CausalLinkType.ReportedBy, Confidence = confidence, Reasoning = reasoning };

    public static CausalLink Contradicts(EventId otherClaim, string? reasoning = null)
        => new() { TargetEventId = otherClaim, Type = CausalLinkType.Contradicts, Confidence = 1f, Reasoning = reasoning };

    public bool IsTemporalCausal() => Type is CausalLinkType.CausedBy or CausalLinkType.EnabledBy or CausalLinkType.MotivatedBy or CausalLinkType.TriggeredBy;
    public bool IsCausal() => Type is CausalLinkType.CausedBy or CausalLinkType.EnabledBy or CausalLinkType.MotivatedBy or CausalLinkType.TriggeredBy;
}
