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

## Resolved decisions

All 17 decisions are resolved in `docs/decisions.md` (approved). Corrections applied per user mandate (memory importance, provenance preservation, relationship dimensions, offline time scale, gradual ageing, separation of relationship state vs memory, 500+ scale, Unity independence).

## Remaining open questions

See `docs/decisions.md` → "Remaining Unresolved Decisions". Summary:
- Salience scoring weights and memory capacity numbers per tier/layer.
- Rumour hop limit and trust decay constants.
- Age curve parameters and life-stage thresholds.
- Succession transfer rule set.
- Event bus concurrency confirmation.
- Save file chunking strategy for large worlds.
- Lightweight NPC identity strategy (templates vs. unique).
