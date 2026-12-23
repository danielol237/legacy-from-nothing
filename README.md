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

- Deterministic, fixed-timestep tick loop for reproducibility.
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

The repository is an early engine-independent prototype. Core time, identity, needs, schedule, utility/GOAP-lite decisions, persistence and causal-history code exist with a substantial test suite. The first memory-driven social decision slice matches episodic history to people, places and situations, weights evidence by provenance and confidence, and returns avoid, observe or engage responses. `AiSystem` refreshes the response when context or memory changes and at a coarse simulation cadence. The emotional, semantic and relationship layers, relationship evolution, and persistence of memory state remain incomplete.
