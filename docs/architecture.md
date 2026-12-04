# Architecture

## Simulation loop

```
World.Tick(dt)
  for each INpcSystem in pipeline (ordered):
    system.Update(world, dt)
  eventBus.Flush()
```

- Fixed timestep (default 1/20 s sim time, scaled by time scale).
- Each system iterates the NPC roster once; no system may allocate per-NPC in hot paths.
- State changes go through `IComponentStore<T>`; systems read/write components, never NPC objects directly.

## Components (planned)

- `IdentityComponent`
- `NeedsComponent`
- `ScheduleComponent`
- `AiComponent` (current goal, plan, perception)
- `MemoryComponent`
- `SocialComponent`
- `InventoryComponent`
- `TransformLite` (position, facing) — engine-agnostic floats

## Determinism

- Single seeded `IRng` per world; systems must use it (no `System.Random` statics).
- No `DateTime.Now` in simulation; use `world.Clock`.
- Replay harness records input + seed and re-runs for golden comparison.
