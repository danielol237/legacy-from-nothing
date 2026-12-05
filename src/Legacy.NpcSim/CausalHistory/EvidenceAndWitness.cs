using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.CausalHistory;

/// <summary>Type of evidence linking to an event.</summary>
public enum EvidenceType
{
    PhysicalObject,
    Document,
    Environmental,
    Testimonial,
    Digital,
    Biological,
    MemoryTrace
}

/// <summary>Reference from evidence to the event that produced it.</summary>
public readonly record struct EvidenceReference
{
    public EvidenceId EvidenceId { get; init; }
    public EvidenceType Type { get; init; }
    public string Description { get; init; }
    public float Reliability { get; init; }
    public bool IsDirect { get; init; }
}

public readonly record struct EvidenceId(Guid Value)
{
    public static EvidenceId New() => new(Guid.NewGuid());
    public static EvidenceId Empty => new(Guid.Empty);
    public bool IsValid => Value != Guid.Empty;
    public override string ToString() => Value.ToString("N");
}

/// <summary>What a witness knows about an event at the moment of occurrence.</summary>
public readonly record struct EventWitness
{
    public NpcId NpcId { get; init; }
    public ParticipantRole Role { get; init; }
    public bool WasConscious { get; init; }
}
