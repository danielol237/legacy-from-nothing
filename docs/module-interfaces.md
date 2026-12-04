# Module Interfaces & Data Ownership

## Ownership table

| Module | Owns | Public interface (planned) | Read access by others |
|---|---|---|---|
| Core | World, Clock, TierManager, EventBus, RNG, roster, tier state | `IWorld`, `IEventBus`, `IRng`, `ITierManager` | All (read-only world view) |
| Identity | Identity, Appearance, Personality components | `IIdentityStore` | AI, Social, Persistence |
| Needs | Needs component, decay curves | `INeedsStore` | AI, Lifecycle, Persistence |
| Schedule | Schedule component, task queue | `IScheduleStore` | AI, Tier systems, Persistence |
| AI | Ai component (goals/plans/perception) | `IAiStore` | Debug, Persistence |
| Memory | Episodic/Emotional/Semantic/Relationship stores | `IMemoryStore`, `IRelationshipStore` | AI, Social, Lifecycle, Persistence |
| Social | Factions, conversations, rumors | `ISocialSystem` | Memory (via API), Persistence |
| Economy | Inventory, resources | `IEconomyStore` | AI, Persistence |
| Persistence | Snapshot DTOs, (de)serialization | `ISaveLoad` | Core orchestration only |
| Lifecycle | Age, death, succession transfer | `ILifecycleStore` | Core, Memory, Needs |
| Debug | Replay, invariants | `IDebugTools` | Dev only |

## Access rules

- A module may mutate only the components it owns.
- Cross-module reads use the owning module's interface; direct field access forbidden.
- Mutations to another module's data happen through its API or via events on `IEventBus`.
- `Social` never writes relationship edges directly; it calls `IRelationshipStore`.
- `AI` never writes needs/schedule; it emits intents (events) consumed by owning modules.

## Event bus

`IEventBus` (Core) carries immutable event structs: `NeedChanged`, `MemoryAdded`, `RelationshipChanged`, `TierChanged`, `NpcDied`, `NpcAged`. Systems subscribe; no direct calls between modules.

## Missing design decisions (to resolve before implementation)

1. Memory capacity & forgetting policy per tier (FIFO vs. salience-based eviction).
2. Emotional decay function and re-trigger thresholds.
3. Semantic belief confidence model and contradiction resolution.
4. Relationship graph storage (adjacency vs. edge list) for hundreds of NPCs.
5. Tier transition hysteresis (avoid thrashing at boundaries).
6. Ageing rate mapping (sim-time to life stages) and max lifespan.
7. Succession/inheritance rules for death.
8. Serialization format versioning strategy.
9. Whether Appearance is data-only or references asset ids (Unity later).
10. Concurrency: single-threaded tick vs. parallel per-system (determinism).
