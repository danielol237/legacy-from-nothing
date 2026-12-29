# LEGACY: FROM NOTHING — NPC Intelligence & Life Simulation

Independent prototype. Engine-agnostic C# simulation core targeting Unity 6 (C#).

This prototype contains **no Unity dependencies** in `src/Legacy.NpcSim`. It is a pure C# library so it can be
compiled and tested on the device and later dropped into a Unity 6 project as a plain assembly.

## Modules

| Folder | Responsibility |
|---|---|
| `Core` | World, entity ids, component storage, tick clock, seeded RNG, event bus |
| `Identity` | Names, traits, personality vectors, biography seeds |
| `Needs` | Hunger, rest, safety, social, purpose; decay/regeneration curves |
| `Schedule` | Daily routines, time-of-day, task queues, interruptions |
| `AI` | Goal selection, utility scoring, GOAP-lite planner, perception hooks |
| `Memory` | Episodic memory, relationships, grudges/favors, forgetting |
| `Social` | Factions, conversations, rumor propagation |
| `Economy` | Inventory, resources, trade intents |
| `Persistence` | Save/load snapshots, migration versioning |
| `Debug` | Invariants, assertions, deterministic replay harness |

## Design constraints

- Deterministic world clock at 24 in-game hours per real hour, with bounded social movement catch-up.
- Data-oriented NPC state behind interfaces; no engine types.
- O(N) per system; pooled collections; no per-NPC allocations in hot paths.
- Target: hundreds of unique NPCs.

## Build / test

Requires .NET SDK 8.0+ (install via `pkg_install` if missing). Then:

```
dotnet build src/Legacy.NpcSim/Legacy.NpcSim.csproj
dotnet test  tests/Legacy.NpcSim.Tests/Legacy.NpcSim.Tests.csproj
```

## Current implementation status

The repository is an engine-independent NPC intelligence prototype. Core time, identity, needs, schedule, utility/GOAP-lite planning, versioned persistence and causal-history code coexist with memory-aware social simulation. Local spatial discovery gathers several candidates, appraisals drive independent contact initiation and response, outcomes form perspective-specific memories, directional relationship dimensions evolve, and contextual social-visit habits reinforce or weaken. Stage 3B adds bounded emotional traces with simulation-time decay and re-triggering, semantic beliefs with provenance and contradictory evidence, deterministic episodic consolidation, and persistence migration through save format v5. Broad personal motivation, ageing, external world-event adapters and Unity integration remain future work.

The reproducible discovery benchmark runs on CI at 100, 500 and 1,000 NPCs. Results are host-specific. No Android readiness or population-scale guarantee is implied.
