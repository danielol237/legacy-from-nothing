# Approved Architectural Decisions

Status: Approved. Implementation is being added incrementally. The initial episodic-memory slice is implemented in `src/Legacy.NpcSim/Memory/`. Other decisions remain architectural guidance until their corresponding systems are built and verified.

## Memory

### D1. Memory capacity & forgetting policy
- Decision: Salience-weighted eviction (emotional intensity, personal relevance, repetition, recency, consequences). Important memories are never discarded solely due to storage limits; instead archive to a cold store or raise capacity. Tier caps scale capacity but protected memories remain.
- Reasoning: Preserves narrative continuity; avoids losing critical events.
- Trade-offs: Higher memory cost; requires salience scoring and protected flags.
- Performance: O(log n) eviction; protected set checked first. For 500 full NPCs + thousands lightweight, cold storage keeps hot set bounded.
- Unity 6: Save size grows; migration must handle protected flags.

### D2. Episodic granularity
- Decision: Hybrid capture (fine-grained at Tier 0, consolidated episodes at Tier 1+).
- Reasoning: Debuggability + storage efficiency.
- Trade-offs: Consolidation pass cost; scheduling complexity.
- Performance: Off-tick consolidation; O(n) per NPC per tier step.
- Unity 6: Debug tools can inspect pre-consolidation traces.

### D3. Emotional decay & re-trigger
- Decision: Exponential decay with half-life; batched for distant tiers using elapsed sim-time; re-trigger on re-exposure.
- Reasoning: Realistic and cheap (multiply).
- Trade-offs: Tuning half-lives; batched approximation.
- Performance: O(emotions) per update; trivial.
- Unity 6: Mood scalars feed animation blend.

### D4. Semantic belief confidence
- Decision: Confidence float per belief with provenance weight; contradictions reduce confidence; prune below threshold.
- Reasoning: Explainable, cheap.
- Trade-offs: Less expressive than belief networks.
- Performance: O(beliefs) per inference; cap per NPC.
- Unity 6: UI can show belief + confidence.

### D5. Relationship graph storage
- Decision: Per-NPC sparse dictionary of edges (pooled), with Relationship layer separated from Memory.
- Reasoning: Memory-efficient for hundreds; fast lookup.
- Trade-offs: Dictionary overhead; pooling required.
- Performance: O(edges) memory, O(1) lookup.
- Unity 6: Serialization of sparse edges smaller.

### D6. Rumour propagation & provenance preservation
- Decision: Social-graph traversal with trust decay per hop; provenance tag preserved (Experienced/Told/Inferred/Misremembered). Repetition increments a counter but never changes provenance to Experienced.
- Reasoning: Prevents rumour laundering.
- Trade-offs: More metadata per record.
- Performance: Bounded by hop limit; run during Social updates only.
- Unity 6: Debug overlay can visualize provenance.

## AI

### D7. Decision-making model
- Decision: Utility AI for goal selection + lightweight GOAP for multi-step plans, with plan caching and invalidation on world change.
- Reasoning: Balance flexibility and cost.
- Trade-offs: Planner complexity; cache invalidation bugs.
- Performance: Plan only on goal change; utility O(actions×considerations).
- Unity 6: Debug inspectors show goal/plan.

### D8. Perception model
- Decision: Abstract awareness radius + spatial hash grid in core; Unity bridge may inject real LOS later.
- Reasoning: Engine-agnostic core.
- Trade-offs: Coarse without bridge.
- Performance: O(1) grid queries; tier-gated.
- Unity 6: Bridge replaces with physics queries.

## Needs

### D9. Need curves
- Decision: Linear base with threshold multipliers; coupling via events.
- Reasoning: Cheap, tunable.
- Trade-offs: Less emergent than coupled model.
- Performance: O(needs) per update.
- Unity 6: Need bars drive animations.

## Schedule

### D10. Schedule representation
- Decision: Baseline routine + interruptible task stack.
- Reasoning: Structure + reactivity.
- Trade-offs: Stack depth cap needed.
- Performance: O(tasks) per NPC.
- Unity 6: Drives transforms.

## Core

### D11. Tier transition hysteresis
- Decision: Hysteresis bands + minimum dwell time.
- Reasoning: Avoids thrashing.
- Trade-offs: Delayed tier changes.
- Performance: O(N) per tick + one int per NPC.
- Unity 6: Gates GameObject activation.

### D12. Offline progression
- Decision: Respect game time scale: 24 in-game hours = 1 real hour. Use efficient time-based calculations and scheduled events; no silent catch-up cap discarding elapsed time. Process elapsed world time in bounded chunks for CPU safety but account for all of it.
- Reasoning: Continuity of world time.
- Trade-offs: Load-time CPU cost; must be optimized.
- Performance: Chunked processing; run on load only.
- Unity 6: Load screen progress.

### D13. Concurrency
- Decision: Single-threaded deterministic tick; parallelism only in read-only query phases if profiled.
- Reasoning: Replay determinism.
- Trade-offs: CPU headroom on mobile.
- Performance: O(N×systems); fine for hundreds.
- Unity 6: Unity Jobs can be added in bridge.

## Lifecycle

### D14. Ageing rate & lifespan
- Decision: Configurable curve per species/faction stored in Identity data; gradual observable changes (appearance, behaviour, capabilities) continuously or in small steps; no character replacement at boundaries.
- Reasoning: Narrative continuity.
- Trade-offs: Authoring burden.
- Performance: O(1) per NPC.
- Unity 6: Age drives appearance swaps via asset ids.

### D15. Succession / inheritance
- Decision: Transfer selected relationships/memories to kin/descendants via explicit rules; archive original as ghost record.
- Reasoning: Continuity without sudden replacement.
- Trade-offs: Transfer rule complexity.
- Performance: One-time at death.
- Unity 6: Death events trigger cinematics.

## Persistence

### D16. Serialization & versioning
- Decision: System.Text.Json with versioned DTOs and upgraders; JSON for prototype.
- Reasoning: Debuggable, engine-independent.
- Trade-offs: Size/speed vs binary.
- Performance: Save/load only, not per-frame.
- Unity 6: Unity reads same JSON.

## Identity

### D17. Appearance
- Decision: Pure data descriptors in core; Unity bridge maps to asset ids.
- Reasoning: Engine independence.
- Trade-offs: Extra mapping layer.
- Performance: Negligible.
- Unity 6: Bridge resolves prefabs/materials.

## Mandatory Corrections Applied

1. Memory importance factors: emotional intensity, personal relevance, repetition, recency, consequences. Protected memories never discarded solely due to limits.
2. Provenance preserved across rumour propagation; repetition never converts rumour to witnessed fact.
3. Relationship values evolve through accumulated experiences; dimensions: trust, affection, resentment, loyalty, respect. Emotional consequences persist independently of value changes.
4. Offline progression respects 24 in-game hours = 1 real hour; no silent discard of elapsed time; efficient time-based calculations + scheduled events.
5. Ageing gradual and observable; no character replacement at life-stage boundaries.
6. Relationship graph stores current state; Memory stores experiences influencing it (separate).
7. Target 500 unique identities + thousands lightweight NPCs; correctness over premature optimization.
8. Core remains Unity-independent; Unity functionality in future integration layer.

## Resolved Remaining Decisions (Defaults Adopted)

### R1. Memory capacity (provisional soft budgets)

Soft budgets per NPC per layer (configurable; protected memories exempt from eviction):

| Tier | Episodic | Emotional | Semantic | Relationship |
|---|---|---|---|---|
| 0 (nearby) | 200 | 100 | 100 | all connected |
| 1 (active region) | 100 | 50 | 60 | all connected |
| 2 (distant) | 40 | 20 | 30 | all connected |
| 3 (dormant) | 15 | 10 | 15 | all connected |

- Safeguards: protected memories (high salience) never evicted for capacity; consolidation/summarisation runs before eviction; budgets soft and adjustable.
- Trade-offs: Higher memory for Tier 0; dormant NPCs retain minimal episodic detail but keep relationship graph.
- Performance: Bounded hot sets; cold archive for overflow.
- Unity 6: Budgets tunable per platform memory.

### R2. Rumour propagation
- Default max 2 social hops. Preserve original source, provenance and full transmission history. Repetition increments counter but never changes provenance to Experienced.
- Safeguards: Provenance immutable per record; "Told" stays "Told".
- Trade-offs: Metadata overhead per record.
- Performance: Bounded traversal; run during Social updates only.
- Unity 6: Debug overlay can visualize provenance chains.

### R3. Age curves
- Configurable species-specific lifespan and development curves. Human life stages are descriptive ranges with gradual physical/behavioural development; no abrupt replacement at boundaries.
- Safeguards: Appearance/behaviour/capabilities change continuously or in small observable steps; death is state transition with mourning/inheritance phase, not deletion.
- Trade-offs: Authoring burden; tuning required.
- Performance: O(1) per NPC per tick.
- Unity 6: Age drives appearance swaps via asset ids through bridge.

### R4. Succession / inheritance
- Transfer only explicitly inheritable responsibilities: guardianship, business ownership, faction leadership. Do NOT transfer personal trust, affection, resentment, loyalty, respect or personal memories. Original NPC archived as ghost record; references remain resolvable.
- Safeguards: Transfer rules explicit per responsibility type; no implicit emotional transfer.
- Trade-offs: More bookkeeping for responsibility types.
- Performance: One-time cost at death.
- Unity 6: Death events trigger cinematics via event bus.

### R5. Event bus concurrency
- Confirm deterministic, single-threaded event processing for initial implementation. Events queued and flushed at end of tick. Parallelism only in read-only query phases if profiled later.
- Safeguards: Replay determinism preserved; no concurrent mutation.
- Trade-offs: CPU headroom on mobile; acceptable for hundreds.
- Performance: O(events) per tick.
- Unity 6: Unity Jobs can be added in bridge layer later.

### R6. Save files
- Versioned region-based save chunks; separate global data for NPC identities and cross-region relationships. Atomic writes (write-to-temp + rename) with recovery from incomplete saves (validate checksums on load; fall back to last good save).
- Safeguards: Version field in header; upgraders for older versions; integrity checks.
- Trade-offs: More files; chunk management complexity.
- Performance: I/O bound; chunked to limit memory spikes.
- Unity 6: Unity reads same JSON chunks.

### R7. NPC identity
- Shared templates for baseline data generation only. Every NPC gets unique persistent identity, generated traits, history, relationships and individual state. Templates never make NPCs interchangeable.
- Safeguards: Template is a generator, not an instance; identity id unique and persistent; state always per-instance.
- Trade-offs: Template authoring; generation cost at creation.
- Performance: One-time at NPC creation; negligible runtime.
- Unity 6: Template maps to base prefab; instance overrides via data.

## No remaining unresolved architectural decisions

All prior open questions are now resolved with provisional defaults. Numerical values (memory budgets) are provisional and adjustable via configuration.
