# Stage 3A Limitations & Restoration Order

## In-Memory Limitations

- **Dead letters**: Currently in-memory only. Dead-letter entries are lost on application restart.
- **Idempotency keys**: Currently in-memory only. Cross-restart idempotency is not preserved.

## Required Save Restoration Order

1. Construct `World` and register all systems including `CausalHistorySystem` via `RegisterCausalHistory()`.
2. Call `SaveLoadOrchestrator.ApplySnapshot()` to restore `WorldId`, `NextEventSequence`, and NPC state.
3. Only after restoration, begin ticking the world or producing events.

Restoration must occur before any event producers or world ticks can allocate new events.
