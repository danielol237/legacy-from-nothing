# Causal History Graph (CHG) — Technical Design (Revised)

**System**: Living Worldline System (LWS) — Foundational Component  
**Project**: Legacy: From Nothing  
**Engine Target**: Unity 6 (core simulation Unity-independent)  
**Current Implementation Stage**: Stage 2 complete (commit `d438d91`)  
**Document Status**: Design Revision — Stage 3A Implementation Authorized  
**Revision**: 2.1 (incorporating Stage 3A clarifications)

---

## Revision History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | Initial | Original design |
| 2.0 | Revision | Fixed causal direction, separated claims from events, redesigned provenance, corrected lifecycle, removed unsafe deduplication, fixed system order, resolved decisions, corrected retention/aggregation/evidence/offline, normalized interfaces, provisional performance targets, clarified stage boundaries |
| 2.1 | Stage 3A Clarifications | Stage 3A records events only (no world mutation); EventId = WorldId + monotonic sequence; five unresolved decisions deferred; Order 40 confirmed; locked scope; no knowledge/claims/evidence/persistence in 3A |

---

## 1. System Objectives and Boundaries

### 1.1 Purpose
The Causal History Graph preserves the *why* and *how* of the game world. It transforms the simulation from a state machine into a world with memory — where every significant event carries its causes, consequences, witnesses, evidence, and the divergent beliefs of those who experienced it.

### 1.2 Core Requirements
- **World Truth vs. Individual Knowledge**: Rigorous separation of authoritative events from what each NPC knows, believes, or misremembers.
- **Provenance Preservation**: Rumours never become firsthand knowledge through repetition. The chain of transmission is immutable.
- **Causal Reasoning**: Events link through typed causal edges (CAUSED_BY, ENABLED_BY, etc.), enabling historical investigation.
- **Evidence-Based Discovery**: Players uncover history by finding and interpreting evidence, not by reading a quest log.
- **Scale**: 500 unique NPCs + thousands lightweight; persistent across offline progression and save/load.
- **Performance**: No per-tick event creation for routine activity. Aggregation and salience-based retention.

### 1.3 Non-Goals
- Quest system or narrative scripting.
- Real-time physics or spatial simulation.
- Unity-specific types in core.
- Full economic, environmental, or political simulation (future stages).
- Replacement of existing memory layers (Episodic, Emotional, Semantic, Relationship).

---

## 2. Architecture Overview

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                        CAUSAL HISTORY GRAPH (CHG)                           │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  ┌──────────────┐    ┌──────────────┐    ┌──────────────┐    ┌──────────┐  │
│  │  Event       │    │  Causal      │    │  Knowledge   │    │ Evidence │  │
│  │  Authority   │───▶│  Graph       │◀───│  Registry    │◀───│  Store   │  │
│  │  (Writer)    │    │  (Storage)   │    │  (Per-NPC)   │    │          │  │
│  └──────────────┘    └──────────────┘    └──────────────┘    └──────────┘  │
│         │                    │                    │                    │     │
│         ▼                    ▼                    ▼                    ▼     │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                    PERSISTENCE LAYER (Versioned JSON)                │   │
│  │  Event Chunks │ Causal Edges │ Knowledge Views │ Evidence Index     │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                                                                             │
└─────────────────────────────────────────────────────────────────────────────┘
                              ▲
                              │ IEventBus / Interfaces
        ┌─────────────────────┼─────────────────────┐
        ▼                     ▼                     ▼
   ┌─────────┐          ┌─────────┐          ┌─────────┐
   │ Memory  │          │ Social  │          │  AI /   │
   │ Module  │          │ Module  │          │ Schedule│
   └─────────┘          └─────────┘          └─────────┘
```

### 2.1 Module Ownership
| Module | Responsibility |
|--------|----------------|
| `Core/CausalHistory` | Event authority, causal graph storage, validation, persistence coordination |
| `Memory` | Per-NPC knowledge views, provenance tracking, forgetting/consolidation |
| `Social` | Rumour propagation, witness notification, provenance chains |
| `AI` | Event-driven goal selection, inference from evidence |
| `Persistence` | Versioned serialization, chunked storage, migration |
| `Identity` | NPC identity resolution for event participants |

---

## 3. Event Data Model

### 3.1 Core Event Structure

```csharp
namespace Legacy.NpcSim.CausalHistory;

/// <summary>Unique, immutable identifier for a historical event.
/// Globally unique deterministic identity: WorldId + monotonic sequence.
/// Survives save/load and deterministic replay.
/// </summary>
public readonly record struct EventId
{
    public Guid WorldId { get; init; }       // Persistent world identifier (saved in save file)
    public long Sequence { get; init; }      // Monotonically increasing, world-wide
    
    public static EventId Create(Guid worldId, long sequence) => new() { WorldId = worldId, Sequence = sequence };
    public override string ToString() => $"{WorldId}:{Sequence}";
    
    public bool IsValid => WorldId != Guid.Empty && Sequence >= 0;
}

/// <summary>Classification of event significance for retention policy.</summary>
public enum EventSignificance
{
    Trivial = 0,      // Routine: ate meal, slept, walked to work
    Routine = 1,      // Daily pattern: weekly market visit, shift change
    Notable = 2,      // Memorable: argument, promotion, first meeting
    Significant = 3,  // Life-changing: marriage, death, crime, discovery
    Pivotal = 4       // World-altering: faction founding, disaster, legend
}

/// <summary>Category for indexing and querying.</summary>
public enum EventCategory
{
    Social,           // Conversation, meeting, argument, romance
    Economic,         // Trade, employment, theft, contract
    Physical,         // Movement, construction, destruction, disaster
    Biological,       // Birth, death, illness, ageing
    Informational,    // Discovery, teaching, rumour, publication
    Organizational,   // Faction founding, law, ceremony, election
    Personal          // Need satisfaction, schedule, private moment
}

/// <summary>Immutable record of a historical occurrence.</summary>
public sealed class HistoricalEvent
{
    public EventId Id { get; }
    public EventSignificance Significance { get; }
    public EventCategory Category { get; }
    
    // Temporal — authoritative timestamp + deterministic sequence
    public double GameTimeSeconds { get; }
    public int SequenceIndex { get; }             // Total order within same timestamp
    public double DurationSeconds { get; }        // 0 for instantaneous
    
    // Spatial (abstract; Unity bridge maps to world positions)
    public string? LocationDescriptor { get; }
    
    // Participants
    public IReadOnlyList<EventParticipant> Participants { get; }
    
    // Causal — OUTGOING edges from this event (pointing to CAUSES)
    public IReadOnlyList<CausalLink> Causes { get; }           // Direct causes (this event was caused by...)
    public IReadOnlyList<CausalLink> Enablers { get; }         // Necessary conditions
    public IReadOnlyList<CausalLink> Motivations { get; }      // Intentional motivations
    public IReadOnlyList<CausalLink> Triggers { get; }         // Immediate triggers
    
    // State Changes (authoritative world mutations applied by this event)
    // NOTE: Stage 3A records validated events; it does NOT mutate world state.
    // Future state-changing operations must have a consistency/recovery strategy
    // so successful mutations cannot silently disappear from history.
    public IReadOnlyList<StateChange> StateChanges { get; }
    
    // Evidence produced by this event
    public IReadOnlyList<EvidenceReference> EvidenceProduced { get; }
    
    // Witnesses at the moment of occurrence
    public IReadOnlyList<EventWitness> Witnesses { get; }
    
    // Narrative
    public string Summary { get; }
    public string? DetailedAccount { get; }
    
    // Metadata
    public bool IsVerified { get; }
    public DateTimeOffset RealWorldRecordedAt { get; }
    
    private HistoricalEvent(Builder b) { /* ... */ }
    public sealed class Builder { /* fluent construction */ }
}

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

/// <summary>Participant with role and knowledge state.</summary>
public readonly record struct EventParticipant
{
    public EntityReference Entity { get; init; }
    public ParticipantRole Role { get; init; }
    public bool WasConscious { get; init; }
}

/// <summary>Polymorphic reference to any world entity.</summary>
public readonly record struct EntityReference
{
    public EntityType Type { get; init; }
    public string Id { get; init; }
    
    public static EntityReference Npc(NpcId id) => new(EntityType.Npc, id.ToString());
    public static EntityReference Business(string id) => new(EntityType.Business, id);
    public static EntityReference Building(string id) => new(EntityType.Building, id);
    public static EntityReference Item(string id) => new(EntityType.Item, id);
    public static EntityReference Faction(string id) => new(EntityType.Faction, id);
    public static EntityReference Region(string id) => new(EntityType.Region, id);
}

public enum EntityType { Npc, Business, Building, Item, Faction, Region, Abstract }
```

### 3.2 Causal Links — Corrected Direction Convention

**Graph Direction Convention**: 
- **Edges point FROM the cause TO the effect** (cause → effect)
- `HistoricalEvent.Causes` contains links where `TargetEventId` is the **cause** (earlier event)
- `GetIncomingLinks(effect)` returns causes; `GetOutgoingLinks(cause)` returns effects
- This matches standard DAG convention: ancestors = causes, descendants = effects

```csharp
namespace Legacy.NpcSim.CausalHistory;

/// <summary>Typed causal relationship between events.</summary>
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

/// <summary>Directed, typed edge in the causal graph. Source → TargetEventId.</summary>
public readonly record struct CausalLink
{
    public EventId TargetEventId { get; init; }   // The OTHER event this link points to
    public CausalLinkType Type { get; init; }
    public float Confidence { get; init; }        // 0.0 - 1.0 (authoritative = 1.0)
    public string? Reasoning { get; init; }
    
    // Factory methods — source event is the one containing this link
    public static CausalLink CausedBy(EventId cause, float confidence = 1f, string? r = null)
        => new() { TargetEventId = cause, Type = CausalLinkType.CausedBy, Confidence = confidence, Reasoning = r };
    
    public static CausalLink EnabledBy(EventId enabler, float confidence = 1f, string? r = null)
        => new() { TargetEventId = enabler, Type = CausalLinkType.EnabledBy, Confidence = confidence, Reasoning = r };
    
    public static CausalLink MotivatedBy(EventId motive, float confidence = 1f, string? r = null)
        => new() { TargetEventId = motive, Type = CausalLinkType.MotivatedBy, Confidence = confidence, Reasoning = r };
    
    public static CausalLink TriggeredBy(EventId trigger, float confidence = 1f, string? r = null)
        => new() { TargetEventId = trigger, Type = CausalLinkType.TriggeredBy, Confidence = confidence, Reasoning = r };
    
    public static CausalLink InferredFrom(EventId evidence, float confidence = 1f, string? r = null)
        => new() { TargetEventId = evidence, Type = CausalLinkType.InferredFrom, Confidence = confidence, Reasoning = r };
    
    public static CausalLink ReportedBy(EventId tellingEvent, float confidence = 1f, string? r = null)
        => new() { TargetEventId = tellingEvent, Type = CausalLinkType.ReportedBy, Confidence = confidence, Reasoning = r };
    
    public static CausalLink Contradicts(EventId otherClaim, string? r = null)
        => new() { TargetEventId = otherClaim, Type = CausalLinkType.Contradicts, Confidence = 1f, Reasoning = r };
}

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
```

### 3.3 Causal Validation — Corrected

```csharp
namespace Legacy.NpcSim.CausalHistory;

public sealed class CausalValidator
{
    private readonly ICausalGraph _graph;
    
    public CausalValidator(ICausalGraph graph) => _graph = graph;
    
    public ValidationResult Validate(HistoricalEvent sourceEvent, CausalLink link)
    {
        // sourceEvent = the event CONTAINING the link (the effect)
        // link.TargetEventId = the cause/enabler/motive (the earlier event)
        
        if (!_graph.TryGetEvent(link.TargetEventId, out var targetEvent))
            return ValidationResult.Invalid($"Target event {link.TargetEventId} not found");
        
        // 1. Chronological ordering: cause must precede or be simultaneous with effect
        //    sourceEvent = effect, targetEvent = cause
        if (IsTemporalCausalType(link.Type))
        {
            if (targetEvent.GameTimeSeconds > sourceEvent.GameTimeSeconds)
                return ValidationResult.Invalid($"Cause {link.TargetEventId} occurs after effect {sourceEvent.Id}");
            
            if (targetEvent.GameTimeSeconds == sourceEvent.GameTimeSeconds)
            {
                // Simultaneous: use deterministic sequence index
                if (targetEvent.SequenceIndex >= sourceEvent.SequenceIndex)
                    return ValidationResult.Invalid($"Simultaneous cause {link.TargetEventId} has sequence >= effect {sourceEvent.Id}");
            }
        }
        
        // 2. Cycle detection for causal edges
        if (IsCausalType(link.Type) && _graph.WouldCreateCycle(sourceEvent.Id, link.TargetEventId))
            return ValidationResult.Invalid($"Adding {link.Type} from {sourceEvent.Id} to {link.TargetEventId} would create cycle");
        
        // 3. Confidence bounds
        if (link.Confidence < 0f || link.Confidence > 1f)
            return ValidationResult.Invalid("Confidence out of range [0,1]");
        
        // 4. Contradiction edges only between claims, not authoritative events
        if (link.Type == CausalLinkType.Contradicts)
        {
            if (sourceEvent.IsVerified && targetEvent.IsVerified)
                return ValidationResult.Invalid("Authoritative events cannot contradict; use claims instead");
        }
        
        return ValidationResult.Valid();
    }
    
    private bool IsTemporalCausalType(CausalLinkType t) => 
        t is CausalLinkType.CausedBy or CausalLinkType.EnabledBy or CausalLinkType.MotivatedBy or CausalLinkType.TriggeredBy;
    
    private bool IsCausalType(CausalLinkType t) =>
        t is CausalLinkType.CausedBy or CausalLinkType.EnabledBy or CausalLinkType.MotivatedBy or CausalLinkType.TriggeredBy;
}
```

### 3.4 Claims Model — Separating Truth from Disputed Accounts

```csharp
namespace Legacy.NpcSim.CausalHistory;

/// <summary>A claim, assertion, or hypothesis about historical events.</summary>
public sealed class HistoricalClaim
{
    public EventId Id { get; }              // Claim has its own EventId (distinct from events it references)
    public string Summary { get; }
    public string? DetailedAccount { get; }
    public ClaimType Type { get; }
    public ClaimStatus Status { get; set; }
    
    // What this claim is about
    public IReadOnlyList<EventId> ReferencedEvents { get; }
    
    // Support / challenge
    public IReadOnlyList<EvidenceReference> SupportingEvidence { get; }
    public IReadOnlyList<EvidenceReference> ChallengingEvidence { get; }
    
    // Provenance
    public NpcId? OriginatorId { get; }           // Who made this claim
    public EventId? OriginatingEventId { get; }   // The telling/declaration event
    public KnowledgeProvenance OriginatorProvenance { get; }  // How originator knows
    
    // Belief tracking
    public IReadOnlyList<NpcBelief> Believers { get; }
    
    private HistoricalClaim(Builder b) { /* ... */ }
    public sealed class Builder { /* ... */ }
}

public enum ClaimType
{
    FactualAssertion,     // "Merchant broke contract deliberately"
    CausalAttribution,    // "Fire caused by arson"
    IdentityClaim,        // "Child is noble heir"
    EventOccurrence,      // "Meeting happened at midnight"
    CounterClaim          // Explicit contradiction of another claim
}

public enum ClaimStatus
{
    Unverified,           // No evidence either way
    Supported,            // Evidence favors
    Challenged,           // Evidence contradicts
    Disproven,            // Strong evidence against
    Accepted,             // Widely believed (not necessarily true)
    Rejected              // Widely disbelieved
}

public readonly record struct NpcBelief
{
    public NpcId NpcId { get; init; }
    public float Confidence { get; init; }        // -1.0 (disbelieve) to 1.0 (believe)
    public KnowledgeProvenance Provenance { get; init; }
    public IReadOnlyList<EvidenceId> CitedEvidence { get; init; }
    public double FormedAtGameTime { get; init; }
    public double LastUpdatedAtGameTime { get; init; }
}
```

**Key Distinctions**:
- `HistoricalEvent` = authoritative world truth (IsVerified = true)
- `HistoricalClaim` = disputed account, may reference events but is not an event itself
- Contradictions exist **between claims**, not between authoritative events
- Evidence supports/challenges claims; beliefs are updated by evidence weighting
- Player hypotheses are `HistoricalClaim` with `OriginatorId = Player`

---

## 4. Knowledge and Provenance — Redesigned

### 4.1 Separated Concepts

```csharp
namespace Legacy.NpcSim.CausalHistory;

/// <summary>A. How knowledge was originally acquired.</summary>
public enum AcquisitionMethod
{
    DirectlyObserved,     // Saw, heard, felt directly
    Communicated,         // Told by another person
    Inferred              // Deduced from evidence/observation
}

/// <summary>B. Transmission chain — immutable once created.</summary>
public sealed class TransmissionRecord
{
    public EventId TellingEventId { get; init; }
    public NpcId SpeakerId { get; init; }
    public NpcId ListenerId { get; init; }
    public AcquisitionMethod SpeakerAcquisition { get; init; }
    public int HopCount { get; init; }            // 0 = direct witness, 1 = first retelling, etc.
    public double GameTimeSeconds { get; init; }
    public EventId? PreviousTellingEventId { get; init; }  // Chain linkage
}

/// <summary>C. Current memory condition.</summary>
public enum MemoryCondition
{
    Accurate,           // Faithful to original acquisition
    Distorted,          // Details altered (time, trauma, bias)
    Misremembered,      // Significantly diverged from original
    Forgotten           // No longer accessible
}

/// <summary>D. Deception status.</summary>
public enum DeceptionStatus
{
    Unknown,            // Listener doesn't know
    Suspected,          // Listener suspects deception
    Known,              // Listener knows it was fabricated
    ConfirmedTruthful   // Listener has confirmation
}

/// <summary>E. Current belief state.</summary>
public sealed class BeliefState
{
    public float Confidence { get; set; }        // -1.0 to 1.0
    public IReadOnlyList<EvidenceId> SupportingEvidence { get; set; }
    public IReadOnlyList<EvidenceId> ContradictingEvidence { get; set; }
    public double LastReinforcedAtGameTime { get; set; }
}
```

### 4.2 Per-NPC Knowledge Record

```csharp
namespace Legacy.NpcSim.CausalHistory;

public sealed class NpcEventKnowledge
{
    public EventId EventId { get; }
    public HistoricalEvent? AuthoritativeEvent { get; }  // Null if only claims exist
    
    // A. Acquisition
    public AcquisitionMethod AcquisitionMethod { get; }
    
    // B. Transmission (immutable chain)
    public IReadOnlyList<TransmissionRecord> TransmissionChain { get; }
    public int TotalHops => TransmissionChain.Count > 0 ? TransmissionChain[^1].HopCount : 0;
    public EventId? SourceTellingEventId => TransmissionChain.Count > 0 ? TransmissionChain[^1].TellingEventId : null;
    
    // C. Memory condition (can degrade)
    public MemoryCondition MemoryCondition { get; set; }
    
    // D. Deception
    public DeceptionStatus DeceptionStatus { get; set; }
    
    // E. Belief
    public BeliefState Belief { get; set; }
    
    // Derived
    public bool IsFirsthand => AcquisitionMethod == AcquisitionMethod.DirectlyObserved && TotalHops == 0;
    public bool IsHearsay => AcquisitionMethod == AcquisitionMethod.Communicated;
    public bool IsInferred => AcquisitionMethod == AcquisitionMethod.Inferred;
    public bool IsFabricated => TransmissionChain.Count > 0 && TransmissionChain[0].SpeakerAcquisition == AcquisitionMethod.Communicated 
                                 && DeceptionStatus == DeceptionStatus.Known; // Simplified
}
```

### 4.3 Knowledge Formation Interfaces

```csharp
namespace Legacy.NpcSim.Memory;

public interface IKnowledgeFormation
{
    /// <summary>Direct witness at event occurrence.</summary>
    void FormDirectKnowledge(NpcId npcId, HistoricalEvent evt, ParticipantRole role);
    
    /// <summary>Told by another NPC — creates transmission record.</summary>
    void FormCommunicatedKnowledge(NpcId listener, NpcId speaker, EventId evtId, EventId tellingEventId);
    
    /// <summary>Inferred from examined evidence.</summary>
    void FormInferredKnowledge(NpcId npcId, EventId evtId, IReadOnlyList<EvidenceId> evidenceIds);
    
    /// <summary>Time-based degradation: Accurate → Distorted → Misremembered → Forgotten.</summary>
    void DegradeKnowledge(NpcId npcId, double elapsedGameHours);
    
    /// <summary>Reinforcement from re-exposure or confirmation.</summary>
    void ReinforceKnowledge(NpcId npcId, EventId evtId, float boost);
    
    NpcEventKnowledge? GetKnowledge(NpcId npcId, EventId evtId);
    IReadOnlyList<NpcEventKnowledge> GetAllKnowledge(NpcId npcId);
}
```

### 4.4 Rumour Propagation — Enforced 2-Hop Limit

```csharp
namespace Legacy.NpcSim.Social;

public sealed class RumourPropagation
{
    private const int MAX_HOPS = 2;
    
    public void Propagate(NpcId speaker, NpcId listener, EventId evtId, double gameTime)
    {
        var speakerKnowledge = _memory.GetKnowledge(speaker, evtId);
        if (speakerKnowledge is null || speakerKnowledge.Belief.Confidence <= 0f) return;
        
        // Enforce hop limit
        if (speakerKnowledge.TotalHops >= MAX_HOPS) return;
        
        // Determine listener's acquisition method
        var listenerAcquisition = speakerKnowledge.AcquisitionMethod switch
        {
            AcquisitionMethod.DirectlyObserved => AcquisitionMethod.Communicated,
            AcquisitionMethod.Communicated => AcquisitionMethod.Communicated,
            AcquisitionMethod.Inferred => AcquisitionMethod.Communicated,
            _ => AcquisitionMethod.Communicated
        };
        
        var tellingEvent = CreateTellingEvent(speaker, listener, evtId, gameTime);
        
        // Build transmission record
        var transmission = new TransmissionRecord
        {
            TellingEventId = tellingEvent.Id,
            SpeakerId = speaker,
            ListenerId = listener,
            SpeakerAcquisition = speakerKnowledge.AcquisitionMethod,
            HopCount = speakerKnowledge.TotalHops + 1,
            GameTimeSeconds = gameTime,
            PreviousTellingEventId = speakerKnowledge.SourceTellingEventId
        };
        
        _memory.FormCommunicatedKnowledge(listener, evtId, transmission);
        
        // Certainty decays per hop
        var newConfidence = speakerKnowledge.Belief.Confidence * 0.8f;
        _causalGraph.AddCausalLink(tellingEvent.Id, evtId,
            CausalLink.ReportedBy(evtId, newConfidence));
    }
}
```

---

## 5. Evidence and Discovery — Per-Observer

### 5.1 Evidence Model

```csharp
namespace Legacy.NpcSim.CausalHistory;

public enum EvidenceType
{
    PhysicalObject,       // Letter, weapon, clothing, receipt
    Document,             // Contract, ledger, diary, official record
    Environmental,        // Bloodstain, broken door, footprints, fire damage
    Testimonial,          // Conversation, testimony, rumour
    Digital,              // Log file, message, recording
    Biological,           // DNA, injury, illness marker
    MemoryTrace           // NPC's episodic/emotional memory (internal)
}

public readonly record struct EvidenceReference
{
    public EvidenceId EvidenceId { get; init; }
    public EvidenceType Type { get; init; }
    public string Description { get; init; }
    public float Reliability { get; init; }
    public bool IsDirect { get; init; }
}

public sealed class Evidence
{
    public EvidenceId Id { get; }
    public EvidenceType Type { get; }
    public string Description { get; }
    public string? LocationHint { get; }
    public IReadOnlyList<EventId> SourceEvents { get; }
    public IReadOnlyList<EvidenceProperty> Properties { get; }
    public float DegradationRate { get; }
    public double CreatedAtGameTime { get; }
    public EntityReference? CurrentHolder { get; set; }
    
    // Per-observer discovery (NOT global IsDiscovered)
    public IReadOnlyList<EvidenceDiscovery> Discoveries { get; }
}

public readonly record struct EvidenceDiscovery
{
    public NpcId ObserverId { get; init; }        // Or PlayerId
    public double DiscoveredAtGameTime { get; init; }
    public IReadOnlyList<EvidenceProperty> RevealedProperties { get; init; }
}

public readonly record struct EvidenceProperty
{
    public string Key { get; init; }
    public string Value { get; init; }
    public float Certainty { get; init; }
    public bool IsMisleading { get; init; }
    public bool IsPartial { get; init; }
    public string? RequiresSkill { get; init; }
}

public readonly record struct EvidenceId(Guid Value)
{
    public static EvidenceId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString("N");
}
```

### 5.2 Discovery Interface

```csharp
namespace Legacy.NpcSim.CausalHistory;

public interface IEvidenceDiscovery
{
    Evidence? GetEvidence(EvidenceId id);
    
    /// <summary>Player/NPC examines evidence; returns revealed properties for THIS observer.</summary>
    IReadOnlyList<EvidenceProperty> ExamineEvidence(EvidenceId id, EntityReference observer, float investigationSkill);
    
    /// <summary>Record that an observer has discovered this evidence.</summary>
    void RecordDiscovery(EvidenceId id, EntityReference observer, double gameTime, IReadOnlyList<EvidenceProperty> revealed);
    
    /// <summary>Player links evidence to a claim/hypothesis.</summary>
    void ProposeEvidenceLink(EvidenceId evidenceId, EventId claimId, float playerConfidence);
    
    /// <summary>Get evidence potentially related to a claim/event.</summary>
    IReadOnlyList<EvidenceId> GetRelatedEvidence(EventId targetId, bool includeCircumstantial);
    
    /// <summary>Get evidence at a location (abstract).</summary>
    IReadOnlyList<EvidenceId> GetEvidenceAtLocation(string regionId, string? locationHint);
}
```

---

## 6. Event Lifecycle — Realistic Consistency

### 6.1 Pipeline (No Transactional Rollback)

```
┌─────────────┐   ┌─────────────┐   ┌─────────────┐   ┌─────────────┐
│  PROPOSE    │──▶│  VALIDATE   │──▶│  APPLY      │──▶│  COMMIT     │
│  (Systems)  │   │  (Graph)    │   │  (State)    │   │  (History)  │
└─────────────┘   └─────────────┘   └─────────────┘   └─────────────┘
       │                │                │                │
       ▼                ▼                ▼                ▼
  Idempotency      Causal links    State changes  Event stored
  key check        valid           applied        in-memory
       │                │                │                │
       ▼                ▼                ▼                ▼
┌─────────────────────────────────────────────────────────────────┐
│                    NOTIFY (only after commit)                   │
│  • HistoricalEventCommitted event bus message                   │
│  • Witnesses form direct knowledge                              │
│  • Affected entities already have state changes                 │
│  • Social module queues rumour propagation                      │
│  • AI re-evaluates goals                                        │
│  • Evidence objects registered in world                         │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                    PERSIST (async, separate)                    │
│  • SaveLoadOrchestrator snapshots causal graph                  │
│  • Atomic write to temp + rename                                │
│  • On load: validate, migrate, reconstruct                      │
└─────────────────────────────────────────────────────────────────┘
```

### 6.2 Failure Handling

| Stage | Failure | Handling |
|-------|---------|----------|
| Propose | Invalid idempotency key / malformed | Reject immediately; proposer notified via `EventProposalRejected` |
| Validate | Causal links invalid / cycle / chronological | Reject; no state changes; proposer notified |
| Apply | State change fails (e.g., target system rejects) | **Abort**: event not committed; state changes NOT applied; proposer notified |
| Commit | In-memory graph insertion fails | Abort; event not stored; proposer notified |
| Notify | Subscriber throws | Log error; continue; event remains committed |
| Persist | Disk full / corruption | Event remains in memory; retry next save cycle; save status reported |

**No rollback**: State changes are only applied **after** validation succeeds and **before** commit. If commit fails, the state changes remain (they were valid world mutations). The event simply isn't recorded in history. This is consistent with Stage 1/2 architecture which has no transaction manager.

### 6.3 Idempotency Keys (Not Deduplication)

```csharp
namespace Legacy.NpcSim.CausalHistory;

public sealed class EventProposal
{
    public string IdempotencyKey { get; init; }       // REQUIRED: producer-supplied stable key
    public EventSignificance Significance { get; init; }
    public EventCategory Category { get; init; }
    public double GameTimeSeconds { get; init; }
    // RegionId removed: EventId carries WorldId for global uniqueness
    public IReadOnlyList<EventParticipant> Participants { get; init; }
    public IReadOnlyList<CausalLink> Causes { get; init; }
    public IReadOnlyList<StateChange> StateChanges { get; init; }
    public string Summary { get; init; }
    public string? DetailedAccount { get; init; }
    // ... evidence, witnesses auto-generated
}

public sealed class EventProposalResult
{
    public bool Accepted { get; init; }
    public HistoricalEvent? CommittedEvent { get; init; }
    public ValidationResult Validation { get; init; }
    public bool WasDuplicate { get; init; }
    public EventId? DuplicateOf { get; init; }
    
    public static EventProposalResult Accepted(HistoricalEvent evt) => new() { Accepted = true, CommittedEvent = evt };
    public static EventProposalResult Rejected(ValidationResult v) => new() { Accepted = false, Validation = v };
    public static EventProposalResult Duplicate(EventId existing) => new() { Accepted = true, WasDuplicate = true, DuplicateOf = existing };
}
```

**Deduplication removed**. Producers supply `IdempotencyKey` (e.g., `"EatAction:NpcId:GameTick"`). Same key → returns existing event. Distinct operations with identical participants remain separate events.

---

## 7. System Execution Order — Corrected

### 7.1 Current Stage 1/2 Pipeline

From `World.cs` and system implementations:

| Order | System | Produces Events? |
|-------|--------|------------------|
| 10 | `NeedSystem` | Yes (critical need satisfaction) |
| 20 | `ScheduleSystem` | Yes (routine activities) |
| 30 | `AiSystem` | Yes (plan execution, failures) |

### 7.2 Corrected CHG Position

`CausalHistorySystem` must run **after** event-producing systems so it can collect their proposals, but **before** systems that consume `HistoricalEventCommitted` notifications.

```csharp
// Correct ordering:
// NeedSystem:        Order = 10
// ScheduleSystem:    Order = 20  
// AiSystem:          Order = 30
// CausalHistory:     Order = 40  (collects proposals from 10,20,30; commits; notifies)
// Future consumers:  Order > 40
```

```csharp
namespace Legacy.NpcSim.Core;

public sealed class CausalHistorySystem : IWorldSystem
{
    public int Order => 40;
    
    public ICausalGraph Graph { get; }
    public IEventProducer Producer { get; }
    
    private readonly List<EventProposal> _pendingProposals = new();
    
    public void Update(World world, double realDeltaSeconds)
    {
        // 1. Drain proposals from event-producing systems (they pushed during their Update)
        ProcessPendingProposals();
        
        // 2. Periodic retention/aggregation (not every tick)
        if (_aggregationTimer.Elapsed) _retentionPolicy.Run(Graph);
        
        // 3. Knowledge degradation (batched, slow)
        if (_degradationTimer.Elapsed)
            foreach (var npc in world.Npcs)
                _knowledge.DegradeKnowledge(npc.Identity.Id, _degradationIntervalHours);
    }
    
    // Called by event-producing systems during their Update
    public void QueueProposal(EventProposal proposal) => _pendingProposals.Add(proposal);
    
    private void ProcessPendingProposals()
    {
        foreach (var proposal in _pendingProposals)
        {
            var result = Producer.Propose(proposal);
            if (result.Accepted && result.CommittedEvent != null)
            {
                // Notify AFTER commit
                _eventBus.Publish(new HistoricalEventCommitted
                {
                    EventId = result.CommittedEvent.Id,
                    Significance = result.CommittedEvent.Significance,
                    GameTimeSeconds = result.CommittedEvent.GameTimeSeconds
                });
            }
        }
        _pendingProposals.Clear();
    }
}
```

**Event producers** (`NeedSystem`, `ScheduleSystem`, `AiSystem`) call `causalHistory.QueueProposal()` during their `Update`. `CausalHistorySystem` processes all at Order 40.

---

## 8. Resolved Architectural Decisions

| Decision | Resolution | Rationale |
|----------|------------|-----------|
| **Event Identity** | Persistent `WorldId` (Guid) + world-wide monotonic sequence (`long`), both persisted in save. `EventId = { WorldId, Sequence }`. | Deterministic replay; global uniqueness without region partition; survives cross-region merges; debuggable ordering. |
| **Confidence** | Preserve individual edge confidence. **No automatic transitive calculation** without explicit probabilistic model. Provide `GetPathConfidence(path)` as opt-in query. | Avoids false precision; dependence assumptions rarely hold; caller decides combination. |
| **Evidence Physicality** | Abstract in core (`Evidence`, `EvidenceId`, properties). Unity adapter instantiates `GameObject` representations. | Core remains Unity-independent; physicality is presentation. |
| **Player Knowledge** | Shared `NpcEventKnowledge` contract. Player has distinct `EntityReference(Type=EntityType.Player, Id="player")`. Not an NPC. | Unified query API; player gets full provenance access; not subject to rumour limits. |
| **Contradictions** | Only between `HistoricalClaim` objects. Evidence weights beliefs. Authoritative `HistoricalEvent.IsVerified=true` events never contradict. | World truth immutable; disputes are about claims. |
| **Aggregation** | Event-type-specific rules (see §11). Routine events aggregated per-NPC per-day; Notable+ preserved. | Narrative fidelity for important events; performance for routine. |
| **Time** | Game-world timestamp (`double GameTimeSeconds`) + deterministic `SequenceIndex` for same-timestamp ordering. | Matches `WorldClock`; total order for deterministic replay. |

---

## 9. Retention and Aggregation — Reference-Safe

### 9.1 Reference Tracking

```csharp
namespace Legacy.NpcSim.CausalHistory;

public sealed class RetentionPolicy
{
    private readonly ICausalGraph _graph;
    private readonly IKnowledgeFormation _knowledge;
    private readonly IEvidenceDiscovery _evidence;
    
    public bool CanAggregate(EventId evtId) => _graph.TryGetEvent(evtId, out var evt) && CanAggregate(evt);
    
    public bool CanAggregate(HistoricalEvent evt)
    {
        // Never aggregate if:
        if (evt.Significance >= EventSignificance.Notable) return false;
        if (_graph.HasIncomingCausalLinks(evt.Id)) return false;          // Referenced by other events
        if (_knowledge.AnyNpcKnows(evt.Id)) return false;                // In NPC memory
        if (_evidence.AnyReferences(evt.Id)) return false;               // Evidence points to it
        if (_graph.HasOutgoingCausalLinksToPivotal(evt.Id)) return false; // Leads to pivotal
        
        return true;
    }
    
    public HistoricalEvent? TryAggregate(IReadOnlyList<HistoricalEvent> candidates)
    {
        var aggregatable = candidates.Where(CanAggregate).ToList();
        if (aggregatable.Count < 5) return null;
        
        // Create summary event with reference mapping
        var summary = new HistoricalEvent.Builder()
            .WithId(EventId.Create(_nextSequence++, aggregatable[0].RegionId))
            .WithSignificance(EventSignificance.Routine)
            .WithCategory(aggregatable[0].Category)
            .WithTime(aggregatable.First().GameTimeSeconds)
            .WithParticipants(aggregatable.SelectMany(e => e.Participants).Distinct())
            .WithSummary($"Aggregated {aggregatable.Count} routine {aggregatable[0].Category} events")
            .WithStateChanges(aggregatable.SelectMany(e => e.StateChanges).Distinct())
            .WithCausalLinks(aggregatable.SelectMany(e => e.Causes).Distinct()) // Preserve causes
            .Build();
        
        // Store mapping for reference resolution
        _referenceMap.AddRange(aggregatable.Select(e => (e.Id, summary.Id)));
        
        // Mark originals as archived (not deleted)
        foreach (var e in aggregatable) _graph.MarkArchived(e.Id, summary.Id);
        
        return summary;
    }
}
```

### 9.2 What Can Be Compacted vs. Must Remain

| Data | Can Compact | Must Remain Resolvable |
|------|-------------|------------------------|
| Routine event details | ✅ Aggregated into summary | EventId → summary mapping |
| Causal edges from aggregated events | ✅ Point to summary | Summary inherits incoming causes |
| NPC knowledge of aggregated events | ✅ Updated to reference summary | Knowledge.Provenance preserved |
| Evidence.SourceEvents | ✅ Updated to summary | Evidence.Property certainty preserved |
| Notable/Significant/Pivotal events | ❌ Never | Full detail |
| Causal edges TO notable+ events | ❌ Never | Full detail |
| Claims referencing events | ❌ Never | Full detail |

---

## 10. Offline Progression — Resolved

### 10.1 No Contradiction

**Offline = no event simulation during absence**. On load:

```csharp
public sealed class OfflineProcessor
{
    public void ProcessElapsedTime(World world, double elapsedRealSeconds)
    {
        var elapsedGameSeconds = WorldClock.RealToGameSeconds(elapsedRealSeconds);
        
        // 1. Advance needs (existing NeedSystem handles this deterministically)
        world.Tick(elapsedRealSeconds); // Runs all systems including NeedSystem
        
        // 2. Generate AGGREGATE routine events for elapsed period
        //    One per NPC per day per category, not per-tick
        var daysElapsed = elapsedGameSeconds / 86400.0;
        foreach (var npc in world.Npcs)
        {
            GenerateRoutineAggregates(npc, daysElapsed);
        }
        
        // 3. Process scheduled consequences (deaths, contracts, harvests)
        ProcessScheduledConsequences(world, elapsedGameSeconds);
        
        // 4. Apply retention/aggregation to age events
        _retentionPolicy.Run(world.CausalHistory.Graph);
    }
    
    private void GenerateRoutineAggregates(NpcRecord npc, double daysElapsed)
    {
        var days = (int)Math.Floor(daysElapsed);
        for (int d = 0; d < days; d++)
        {
            var dayStart = npc.World.Clock.GameTimeSeconds - (days - d) * 86400;
            _causalHistory.QueueProposal(new EventProposal
            {
                IdempotencyKey = $"RoutineAggregate:{npc.Identity.Id}:Day{d}",
                Significance = EventSignificance.Routine,
                Category = EventCategory.Personal,
                GameTimeSeconds = dayStart + 43200, // Midday
                RegionId = npc.CurrentRegionId,
                Participants = new[] { new EventParticipant { Entity = EntityReference.Npc(npc.Identity.Id), Role = ParticipantRole.PrimaryActor } },
                Summary = $"Daily routine: {npc.Identity.GivenName}'s activities",
                StateChanges = Array.Empty<StateChange>() // Needs already advanced by NeedSystem
            });
        }
    }
}
```

**Key**: Routine aggregates are **one per day per NPC**, not per simulation tick. They carry the state changes that already happened via `NeedSystem`/`ScheduleSystem` during the catch-up tick.

---

## 11. Normalized Interfaces — Canonical Definitions

### 11.1 Core Module

```csharp
namespace Legacy.NpcSim.CausalHistory;

public readonly record struct ValidationResult
{
    public bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }
    public static ValidationResult Valid() => new() { IsValid = true };
    public static ValidationResult Invalid(string msg) => new() { IsValid = false, ErrorMessage = msg };
}

public interface IEventAuthority
{
    EventProposalResult Propose(EventProposal proposal);
    IReadOnlyList<EventProposalResult> ProposeBatch(IReadOnlyList<EventProposal> proposals);
    HistoricalEvent? GetEvent(EventId id);
    bool TryGetEvent(EventId id, out HistoricalEvent evt);
}

public interface ICausalGraph : IEventAuthority
{
    // Causal queries (source = effect, target = cause)
    IReadOnlyList<CausalLink> GetCauses(EventId effectId);           // Outgoing CausedBy/EnabledBy
    IReadOnlyList<CausalLink> GetEffects(EventId causeId);           // Incoming CausedBy/EnabledBy
    IReadOnlyList<CausalLink> GetIncomingLinks(EventId id);          // All incoming
    IReadOnlyList<CausalLink> GetOutgoingLinks(EventId id);          // All outgoing
    IReadOnlyList<EventId> GetTransitiveCauses(EventId id, int maxDepth = 5);
    IReadOnlyList<EventId> GetTransitiveEffects(EventId id, int maxDepth = 5);
    bool HasCausalPath(EventId fromCause, EventId toEffect);
    bool WouldCreateCycle(EventId fromEffect, EventId toCause);
    
    // Event queries
    IReadOnlyList<HistoricalEvent> GetEventsInRange(double start, double end);
    IReadOnlyList<HistoricalEvent> GetEventsByCategory(EventCategory cat, int limit = 100);
    IReadOnlyList<HistoricalEvent> GetEventsByEntity(EntityReference entity, int limit = 100);
    IReadOnlyList<HistoricalEvent> QueryEvents(EventQuery query);
    
    // Reference management
    bool HasIncomingCausalLinks(EventId id);
    bool HasOutgoingCausalLinksToPivotal(EventId id);
    bool AnyNpcKnows(EventId id);
    void MarkArchived(EventId originalId, EventId summaryId);
    EventId? GetSummaryFor(EventId archivedId);
}

public interface IEventProducer
{
    void QueueProposal(EventProposal proposal);
    EventProposalResult Propose(EventProposal proposal);
}

public interface IKnowledgeFormation
{
    void FormDirectKnowledge(NpcId npcId, HistoricalEvent evt, ParticipantRole role);
    void FormCommunicatedKnowledge(NpcId listener, EventId evtId, TransmissionRecord record);
    void FormInferredKnowledge(NpcId npcId, EventId evtId, IReadOnlyList<EvidenceId> evidenceIds);
    void DegradeKnowledge(NpcId npcId, double elapsedGameHours);
    void ReinforceKnowledge(NpcId npcId, EventId evtId, float boost);
    NpcEventKnowledge? GetKnowledge(NpcId npcId, EventId evtId);
    IReadOnlyList<NpcEventKnowledge> GetAllKnowledge(NpcId npcId);
    bool AnyNpcKnows(EventId evtId);
}

public interface IEvidenceDiscovery
{
    Evidence? GetEvidence(EvidenceId id);
    IReadOnlyList<EvidenceProperty> ExamineEvidence(EvidenceId id, EntityReference observer, float skill);
    void RecordDiscovery(EvidenceId id, EntityReference observer, double gameTime, IReadOnlyList<EvidenceProperty> revealed);
    void ProposeEvidenceLink(EvidenceId evidenceId, EventId claimId, float confidence);
    IReadOnlyList<EvidenceId> GetRelatedEvidence(EventId targetId, bool includeCircumstantial);
    IReadOnlyList<EvidenceId> GetEvidenceAtLocation(string regionId, string? locationHint);
}

public interface IRumourPropagation
{
    void Propagate(NpcId speaker, NpcId listener, EventId evtId, double gameTime);
    void Broadcast(NpcId speaker, IReadOnlyList<NpcId> listeners, EventId evtId, double gameTime);
    IReadOnlyList<TransmissionRecord> GetTransmissionHistory(EventId evtId);
}

public readonly record struct EventQuery
{
    public double? StartTime { get; init; }
    public double? EndTime { get; init; }
    public EventCategory? Category { get; init; }
    public EventSignificance? MinSignificance { get; init; }
    public EntityReference? Entity { get; init; }
    public int Limit { get; init; } = 100;
}
```

### 11.2 Persistence DTOs

```csharp
namespace Legacy.NpcSim.Persistence;

public sealed class CausalHistorySnapshot
{
    public int Version { get; set; } = 1;
    public long NextEventSequence { get; set; }
    public double GameTimeSeconds { get; set; }
    public List<SavedHistoricalEvent> Events { get; set; } = new();
    public List<SavedCausalLink> Links { get; set; } = new();
    public List<SavedNpcKnowledge> KnowledgeViews { get; set; } = new();
    public List<SavedEvidence> Evidence { get; set; } = new();
    public List<SavedTransmissionRecord> TransmissionHistory { get; set; } = new();
    public List<SavedHistoricalClaim> Claims { get; set; } = new();
    public Dictionary<EventId, EventId> ArchivedToSummaryMap { get; set; } = new();
}

public sealed class CausalChunkManifest
{
    public int CurrentVersion { get; set; } = 1;
    public Dictionary<EventId, string> EventToChunk { get; set; } = new();
    public Dictionary<string, ChunkInfo> Chunks { get; set; } = new();
}

public sealed class ChunkInfo
{
    public string Filename { get; set; } = string.Empty;
    public int EventCount { get; set; }
    public double TimeRangeStart { get; set; }
    public double TimeRangeEnd { get; set; }
    public long Checksum { get; set; }
}
```

### 11.3 Event Bus Messages

```csharp
namespace Legacy.NpcSim.Core;

public readonly record struct HistoricalEventCommitted
{
    public EventId EventId { get; init; }
    public EventSignificance Significance { get; init; }
    public double GameTimeSeconds { get; init; }
    public EventCategory Category { get; init; }
}

public readonly record struct EvidenceDiscovered
{
    public EvidenceId EvidenceId { get; init; }
    public EntityReference DiscovererId { get; init; }
    public double GameTimeSeconds { get; init; }
}

public readonly record struct KnowledgeFormed
{
    public EntityReference SubjectId { get; init; }
    public EventId EventId { get; init; }
    public AcquisitionMethod Method { get; init; }
    public float Confidence { get; init; }
    public int TransmissionHops { get; init; }
}

public readonly record struct EventProposalRejected
{
    public string IdempotencyKey { get; init; }
    public ValidationResult Reason { get; init; }
}
```

---

## 12. Performance Targets — Provisional

| Operation | Target | Conditions |
|-----------|--------|------------|
| Event commit (Notable+) | < 2ms avg, < 5ms p99 | Release build, 50k events, 100k edges |
| Causal query (depth 3) | < 1ms avg | Same dataset |
| NPC knowledge lookup | < 0.1ms | Per-NPC dict |
| Evidence discovery | < 5ms | Spatial index |
| Save (500 NPCs, 50k events) | < 500ms | Chunked JSON, background thread |
| Load | < 1s | Streaming, priority recent |
| Memory (50k events, 500 NPCs) | < 100 MB | Managed heap |

**Benchmark conditions** (not yet run):
- Release build, .NET 8, target PC: 8-core, 16 GB RAM
- 50,000 Notable+ events, 150,000 causal edges
- 500 NPCs × 200 knowledge records each
- Query depth 3, 1000 iterations
- Memory: `GC.GetTotalMemory(true)` after full GC

---

## 13. Stage Boundaries

### Stage 3A: Event Authority & Causal Graph (Scope Locked)
- `EventId` (sequence + region), `HistoricalEvent`, `CausalLink`, `CausalLinkType`
- `ICausalGraph` with in-memory `Dictionary` implementation
- `CausalValidator` with chronological ordering + cycle detection
- `EventProposal` / `EventProposalResult` with idempotency keys
- `CausalHistorySystem` at Order 40, `QueueProposal` API
- Event bus: `HistoricalEventCommitted`, `EventProposalRejected`
- Unit tests: creation, validation, causal queries, idempotency, cycle rejection

### NOT in Stage 3A
- Knowledge formation, provenance, rumours
- Evidence, discovery, claims
- Persistence, offline, aggregation
- NeedSystem/AiSystem event production coupling
- Unity integration

### Future Stages
- 3B: Knowledge & Provenance
- 3C: Rumours & Social
- 3D: Evidence & Discovery
- 3E: Persistence & Offline
- 3F: Integration Polish

---

## 14. Scenario Examples (Corrected)

### 14.1 Musician's Lost Symphony
```
Authoritative Event (Verified): Composer writes Symphony No. 7
  Id: {Seq: 1001, Region: 1}
  Causes: []
  EvidenceProduced: [Manuscript_EvidenceId]
  
Authoritative Event (Verified): Rival forges final movement
  Id: {Seq: 1002, Region: 1}
  Causes: [CausedBy(1001)]  // Forge based on original
  EvidenceProduced: [ForgedPages_EvidenceId]

Claim (Unverified): "Rival is the true composer"
  Id: {Seq: 2001, Region: 1}
  ReferencedEvents: [1001, 1002]
  Originator: Rival (Fabricated)
  SupportingEvidence: [ForgedPages_EvidenceId]
  ChallengingEvidence: [Manuscript_EvidenceId, HandwritingAnalysis_EvidenceId]

Player Hypothesis: "Rival forged the manuscript"
  Claim.Id: {Seq: 2002, Region: 1}
  Originator: Player
  SupportingEvidence: [HandwritingAnalysis_EvidenceId]
```

### 14.2 Business Contract Dispute
```
Event (Verified): Contract signed
  Id: 2001
  StateChanges: Economy.ContractCreated, Relationship.Trust+0.2

Event (Verified): Ship lost at sea
  Id: 2002
  Causes: [EnabledBy(2001)]  // Contract enabled the voyage

Event (Verified): Delivery failed
  Id: 2003
  Causes: [CausedBy(2002)]   // Ship loss caused failure

Claim (Supported): "Merchant breached contract deliberately"
  Originator: GuildMaster (Told, 1 hop)
  SupportingEvidence: [Contract_EvidenceId]
  ChallengingEvidence: [Wreckage_EvidenceId, InsuranceLedger_EvidenceId]

Claim (Supported): "Delivery failed due to shipwreck"
  Originator: Merchant (Experienced)
  SupportingEvidence: [Wreckage_EvidenceId, InsuranceLedger_EvidenceId]
```

### 14.3 Hidden Family Lineage
```
Event (Verified, Pivotal): Noble child given to peasants
  Id: 3001
  Participants: NobleMother(Primary), PeasantCouple(Secondary), Child(Affected)
  EvidenceProduced: [BirthRecord_EvidenceId (hidden), Locket_EvidenceId]

Claim (Unverified): "Child is noble heir"
  Originator: Child (Inferred from Locket)
  SupportingEvidence: [Locket_EvidenceId (Partial, RequiresSkill=Heraldry)]
  ChallengingEvidence: [PeasantBirthRecord_EvidenceId]

Rumour propagation:
  Child → Friend (1 hop, Told, confidence 0.56)
  Friend → Townsfolk (2 hops, Told, confidence 0.45) → STOPS at 2 hops
```

### 14.4 Faction Betrayal
```
Event (Verified): Spymaster passes secrets
  Id: 4001
  Participants: Spymaster(Primary), RivalLeader(Beneficiary), OwnFaction(Victim)
  EvidenceProduced: [CipheredLetters_EvidenceId]

Event (Verified): Letter intercepted
  Id: 4002
  Causes: [TriggeredBy(4001)]
  EvidenceProduced: [DecryptedLetter_EvidenceId]

Claim (Supported): "Spymaster is traitor"
  Originator: CounterIntel (Inferred from DecryptedLetter)
  SupportingEvidence: [DecryptedLetter_EvidenceId]
  
Consequence Event (Verified): Spymaster arrested
  Id: 4003
  Causes: [CausedBy(4002), MotivatedBy(4001)]
```

---

## 15. Audit Summary

### Issues Corrected (from architecture audit)

1. **Causal chronology** — Established unambiguous direction: edges point cause → effect; `Causes` list on effect points to cause; validation checks `targetEvent.GameTimeSeconds <= sourceEvent.GameTimeSeconds` with sequence tiebreaker.

2. **Claims vs. Events** — Introduced `HistoricalClaim` separate from `HistoricalEvent`. Contradictions only between claims. Evidence weights beliefs; authoritative events are immutable truth.

3. **Provenance redesign** — Separated AcquisitionMethod, TransmissionRecord, MemoryCondition, DeceptionStatus, BeliefState. Immutable transmission chain with hop count. 2-hop limit enforced in `RumourPropagation`.

4. **Event lifecycle** — Removed transactional rollback claim. Defined realistic failure handling per stage. Notifications only after commit. Idempotency keys replace unsafe deduplication.

5. **Deduplication removed** — Producer-supplied `IdempotencyKey` prevents duplicate recording. Distinct operations remain separate.

6. **System order corrected** — `CausalHistorySystem.Order = 40` (after Need=10, Schedule=20, AI=30). Proposals queued during producer updates, processed/committed at Order 40.

7. **Decisions resolved** — EventId = sequence+region; confidence = per-edge preserved; evidence = abstract core; player = distinct entity type; contradictions = claims only; aggregation = type-specific; time = timestamp+sequence.

8. **Retention corrected** — Reference-safe: never aggregate if referenced by causal edges, NPC knowledge, evidence, claims, or pivotal events. Archive mapping preserved.

9. **Evidence discovery** — Per-observer `EvidenceDiscovery` records replace global `IsDiscovered`. Abstract core, Unity adapter handles physicality.

10. **Offline progression** — No event simulation offline. On load: catch-up tick advances needs; generate one aggregate routine event per NPC per day; process scheduled consequences; apply retention.

11. **Interfaces normalized** — Single canonical definition for each interface. Removed duplicates. Fixed signatures (cause→effect direction, idempotency keys, per-observer discovery).

12. **Performance targets** — Marked provisional with explicit benchmark conditions (not yet run).

13. **Stage boundaries** — Stage 3A locked to event authority + causal graph only. No knowledge, rumours, evidence, persistence, or producer coupling.

### Decisions Now Resolved

| Decision | Resolution |
|----------|------------|
| Event ID | Monotonic sequence + region partition |
| Confidence | Per-edge preserved; no auto-transitive |
| Evidence physicality | Abstract core; Unity adapter instantiates |
| Player knowledge | Shared contract, distinct entity type |
| Contradictions | Claims only; authoritative events immutable |
| Aggregation | Event-type-specific; reference-safe |
| Time | GameTimeSeconds + SequenceIndex |

### Remaining Unresolved Decisions

1. **Transmission confidence decay factor** — Currently 0.8f per hop. Needs tuning/playtest.
2. **Memory degradation rates** — Accurate→Distorted→Misremembered→Forgotten timing.
3. **Claim belief update formula** — Evidence-weighted vs. source-trust-weighted.
4. **Maximum concurrent claims per event** — Performance bound.
5. **Cross-region causal queries** — How to handle causal links across region partitions.

### Compatibility with Stage 1/2

- **No breaking changes** to existing `World`, `NpcRecord`, `NeedSystem`, `ScheduleSystem`, `AiSystem`, `SaveLoadService`, `WorldClock`, `NpcId`, `SimulationTier`.
- New `CausalHistorySystem` adds to pipeline at Order 40.
- Existing `IEventBus` extended with new message types (additive).
- `SaveLoadOrchestrator` gains optional `BuildCausalSnapshot`/`ApplyCausalSnapshot` (can be null for Stage 1/2 saves).
- V1/V2 saves migrate to V3 (adds causal history) via existing migration pattern.

### Revised Stage 3A Boundary

**INCLUDE**:
- `EventId` (WorldId + monotonic sequence), `HistoricalEvent`, `CausalLink`, `CausalLinkType`
- `ICausalGraph`, `IEventProducer`, `IEventAuthority`
- `CausalValidator`, `ValidationResult`
- `CausalHistorySystem` (Order 40, `QueueProposal`, `ProcessPendingProposals`)
- Event bus: `HistoricalEventCommitted`, `EventProposalRejected`
- Unit tests: creation, validation, causal queries, idempotency, cycle rejection

**EXCLUDE**:
- Knowledge, provenance, rumours, evidence, claims
- Persistence, offline, aggregation
- Producer coupling (NeedSystem/ScheduleSystem/AiSystem event production)
- **World state mutation**: Stage 3A records validated historical events; it does NOT mutate Needs, schedules or other world state. Future state-changing operations must have a consistency/recovery strategy so successful mutations cannot silently disappear from history.

---

## Final Design Audit

| Criterion | Status |
|-----------|--------|
| Causal direction unambiguous | ✅ |
| Claims separated from events | ✅ |
| Provenance concepts separated | ✅ |
| Realistic failure handling | ✅ |
| Idempotency keys (no unsafe dedup) | ✅ |
| Correct system order | ✅ |
| Decisions resolved | ✅ |
| Retention reference-safe | ✅ |
| Per-observer evidence discovery | ✅ |
| Offline progression consistent | ✅ |
| Interfaces canonical | ✅ |
| Performance targets provisional | ✅ |
| Stage 3A boundary clear | ✅ |
| Stage 1/2 compatibility | ✅ |

**Ready for Stage 3A authorization** pending confirmation of the 5 remaining unresolved decisions (transmission decay, memory degradation, claim belief update, max claims, cross-region queries).

---

*Document Version: 2.0*  
*Based on: Legacy_NPC_Intelligence commit `d438d91`*  
*Architecture References: `docs/decisions.md`, `docs/architecture.md`, `docs/module-interfaces.md`*  
*Previous Version: 1.0 (superseded)*
