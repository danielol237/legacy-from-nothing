# Architecture (Revised)

## NPC Memory Layers

Four distinct layers, each owned by `Memory/` but with separate stores and update rules:

1. **Episodic** — time-stamped events the NPC experienced or was told about (what/where/when/who).
2. **Emotional** — affective residues attached to entities/events (fear, trust, grief). Decays over time; can be re-triggered.
3. **Semantic** — generalized facts and beliefs ("the bridge is unsafe", "wolves hunt at night"). Derived from episodic + inference; can be wrong.
4. **Relationship** — per-other-NPC bond state (affinity, obligation, rivalry, kinship). Persists across distance.

### Implementation status at Stage 3B

The episodic layer stores immutable provenance and experience factors, plus optional situation, target, location and valence context. `MemorySalience` combines emotional intensity, personal relevance, repetition, recency and consequences. `EpisodicMemoryStore` provides per-NPC hot storage, salience-ordered recall and soft-cap eviction that protects explicitly marked memories.

`AI/MemoryAwareSocialDecision` is the first consumer. It matches memories to a current person/place/situation, decays confidence over simulation time, weights evidence by provenance and combines the result with personality to produce an `Avoid`, `Observe` or `Engage` response. Experienced events are treated as known experience, inferred and sufficiently confident told events as beliefs, and uncertain told or misremembered events as suspicions. `AiSystem` refreshes this response when the opportunity changes, memory contents change or one simulation hour passes.

Stage 3B implements the emotional, semantic and consolidation layers. `EmotionalMemoryStore` keeps bounded affective traces with exponential simulation-time decay, re-triggering, salience-based capacity handling and protected entries. `SemanticMemoryStore` keeps bounded propositions with confidence, supporting and contradicting evidence counts, provenance, up to eight evidence references and confidence decay. Contradictory evidence remains inspectable even when it drives confidence to zero, then becomes eligible for pruning on a later decay pass.

`MemoryConsolidationSystem` deterministically examines at most 16 salient episodic memories per eligible NPC update. Target memories become emotional traces and revisable beliefs such as `is trustworthy`; location memories become `is safe and beneficial`. Distant and dormant NPCs are skipped. Social actions write episodic, emotional, semantic and habit state immediately, while arbitrary episodic experiences are consolidated when the system is registered with `World`.

## Social encounters, habits and persistence

`SocialEncounterSystem` refreshes an engine-independent spatial hash every five real seconds and retains up to eight local candidates per NPC. Same-location and availability checks happen before candidate ranking. Prior target memories and relationship familiarity can outweigh a small distance advantage. Introverted NPCs with satisfied social needs can choose solitude. Empty cells are discarded after refresh so travel does not grow the index indefinitely.

`AiSystem` appraises the selected candidate. `SocialActionSystem` can initiate contact independently. The receiver appraises the initiator from their own memories and personality, and can accept, hesitate with a brief acknowledgement, or reject. `SocialOutcomeInterpreter` derives distinct participant valences from intent, response, personality and needs. Those interpretations produce separate episodic memories and directional relationship updates. Support offers can strengthen dependence when a recipient has an unmet purpose need. Greetings alone do not imply dependence.

Visible approach and withdrawal use a rate of one world unit per real second, capped at 0.8 seconds of visible movement per `World.Tick` call. The cap bounds catch-up for a large elapsed input. The world clock still advances the complete elapsed input at 24 in-game hours per real hour. `World.AdvanceOffline` sends the full elapsed interval once to time-based systems and suppresses visible social movement, so offline progression does not replay presentation steps.

`HabitStore` records contextual action tendencies. Rewarded encounters reinforce a social-visit tendency at the current location, negative outcomes weaken an existing tendency, and unreinforced tendencies decay with a 30-day simulation half-life. Tendencies can influence candidate ranking and are not obligations or schedules.

Save format version 5 captures identity/personality, current needs and schedule state, position/location/activity, social cooldowns, episodic memories, emotional traces, semantic beliefs with evidence references, directional relationship dimensions, habits and simulation time. References to other NPCs and memory values are validated against the save roster and supported enum/range rules. Versions 1 through 4 migrate to version 5. Unity types remain outside the persistence DTOs.

The benchmark project measures spatial discovery at 100, 500 and 1,000 NPCs, including elapsed time per tick, thread allocations, retained heap delta, process working set and retained cell count. These are reproducible measurements for the benchmark host, not Android performance claims.

## Boundary with the wider game

The wider game design describes Resonance Combat as a proposed signature mechanic built around ability combinations, environmental influence, counterplay, defensive reactions, chaining and tactical positioning. That combat model belongs to the game combat systems. This NPC engine does not replace it with NPC utility scoring or duplicate combat resolution. The engine can later consume authoritative combat and institution outcomes as world events, then form individual memories and responses through its existing event and persistence boundaries.

## Memory Provenance

Every memory record carries a `Provenance` tag:
- `Experienced` — directly sensed.
- `Told` — received from another NPC/player (may be false).
- `Inferred` — derived by the NPC's own reasoning.
- `Misremembered` — drifted from original (aging, trauma, rumor).

Provenance affects trust weighting, decay rate, and whether the memory can be shared as truth.

## Simulation Tiers (LOD for NPCs)

| Tier | Scope | Update cadence | Fidelity |
|---|---|---|---|
| 0 | Nearby (player/active camera) | Every tick | Full: AI, needs, perception, social, animation hooks |
| 1 | Active region | Scheduled (e.g. 1 Hz) | Needs + schedule + coarse AI |
| 2 | Distant | Time-based batched | Needs decay + schedule advance only |
| 3 | Dormant | Background progression | Minimal: lifecycle, economy, global events |

**Rule:** Important connected NPCs (kin, rivals, quest-givers, faction leaders) retain their Relationship + Memory layers regardless of tier; only their behavioral fidelity degrades.

Tier assignment is owned by `Core/` (a `TierManager` system) and is a pure function of distance + connectivity + player proximity.

## Separation of Concerns

Each NPC's data is split into independent components owned by distinct modules:
- Identity (Identity) — immutable-ish core identity.
- Appearance (Identity) — visual descriptors; swappable without identity change.
- Personality (Identity) — traits, temperament.
- Needs (Needs).
- Memories (Memory) — four layers.
- Relationships (Memory/Social) — graph edges.
- Schedule (Schedule).
- Simulation state (Core) — tier, last-update time, dirty flags.

No module may read another's component internals; access via published interfaces.

## Lifecycle: Gradual Ageing & Death

- `Lifecycle` system (new module `Lifecycle/`) advances age in sim-time.
- Age affects: needs baselines, memory fidelity, relationship bonds, physical capability stats.
- Death is a state transition with a mourning/inheritance phase; the NPC record is archived, not deleted, and references remain resolvable (ghost records) so relationships/memories stay consistent.
- No sudden character replacement: descendants or successors are new NPCs that inherit selected relationships/memories via explicit transfer rules.

## Unity 6 Integration

- Core has zero Unity references. A thin `UnityBridge/` (future) maps components to GameObjects/MonoBehaviours and drives the tick from `Update`.
- Data is serialized via plain DTOs (System.Text.Json) so save files are engine-independent.

## Approved Decisions

All 17 architectural decisions are recorded and approved in `docs/decisions.md`, including mandatory corrections (memory importance, provenance preservation, relationship dimensions, offline time scale, gradual ageing, relationship-state/memory separation, 500+ scale, Unity independence).

## Module Interfaces & Data Ownership

See `docs/module-interfaces.md`. Summary:
- `Core` owns World, Clock, TierManager, EventBus, RNG, roster.
- `Identity` owns Identity/Appearance/Personality components.
- `Needs` owns Needs component + decay curves.
- `Schedule` owns Schedule component + task queue.
- `AI` owns Ai component (goals/plans) but reads Needs/Schedule/Memory via interfaces.
- `Memory` owns all four memory layers + Relationship graph.
- `Social` owns factions/conversations; mutates Memory relationships via Memory's API only.
- `Economy` owns inventory/resources.
- `Persistence` owns snapshot DTOs; no business logic.
- `Lifecycle` owns age/death state transitions.
- `Debug` owns replay/invariants; read-only access.

Events flow through `IEventBus` (Core). Cross-module calls go through interfaces declared in the owning module's public surface.
