namespace Legacy.NpcSim.CausalHistory;

/// <summary>Role of a participant in the event.</summary>
public enum ParticipantRole
{
    PrimaryActor,      // Initiator
    SecondaryActor,    // Active participant
    Affected,          // Impacted but not acting
    Observer,          // Present, not directly involved
    Beneficiary,       // Gains from event
    Victim             // Harmed by event
}

/// <summary>Participant with role and consciousness state.</summary>
public readonly record struct EventParticipant
{
    public EntityReference Entity { get; init; }
    public ParticipantRole Role { get; init; }
    public bool WasConscious { get; init; }
}
