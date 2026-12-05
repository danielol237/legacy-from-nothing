# Stage 3A Limitations & Restoration Order

## In-Memory Only State

The following are **in-memory only** and are lost on application restart:

- **Dead letters** (`CausalHistorySystem._deadLetters`): exhausted proposals, their
  cumulative retry counts and last error are inspectable and retryable via
  `RetryDeadLetter(id)` within the same session only.
- **Idempotency keys and payloads** (`CausalGraph._idempotencyKeys`,
  `_idempotencyPayloads`): cross-restart idempotency is **not** preserved. After a
  restart, a repeated proposal is treated as new. Persisting these together with
  committed CHG events is deferred to a later stage.

## Required Save Restoration Order

1. Construct `World`.
2. Register all systems, including `CausalHistorySystem`, via
   `World.RegisterCausalHistory(...)`. This must happen **outside** an active tick;
   it throws `InvalidOperationException` while `_isTicking` is true.
3. Call `SaveLoadOrchestrator.ApplySnapshot(...)` to restore `WorldId`,
   `NextEventSequence` and NPC state. This throws if the document carries CHG
   identity metadata but no `CausalHistorySystem` is registered.
4. Only then begin ticking the world or producing proposals.

Restoration must complete before any event producer or world tick can allocate a
new `EventId`.

## Catastrophic Failure Limitation

`CausalGraph.Propose` prepares the event, all validation and the temporary
adjacency maps before publishing. Ordinary exceptions therefore cannot leave
partial state. An unrecoverable out-of-memory condition during the final
publication assignments can still leave the graph partially updated; this cannot
reasonably be rolled back and is accepted for Stage 3A.

## Unsupported Operations

`AnyNpcKnows`, `MarkArchived` and `GetSummaryFor` throw
`NotSupportedException`. Knowledge tracking, archival and aggregation belong to
later stages. No Stage 1, 2 or 3A code path calls them.

## Unstable WorldId on Backup/Temp Recovery

Migration persistence only runs on the **primary** load path
(`allowMigrationPersist: true`). If the primary save is corrupt or missing and the
document is instead recovered from a `.bak` or `.tmp` file, the recovered V2
document is migrated **in memory only** and is not written back to disk.

Consequence: repeated recovery loads of the same V2 backup can each produce a
**different** `WorldId`. This affects only the corrupt-primary recovery path; a
healthy V2 save migrates once and is stable thereafter.

## Deferred to Later Stages

- Cross-restart idempotency (keys persisted together with committed CHG events).
- Durable dead-letter storage.
- Full CHG event-history persistence (Stage 3A persists only `WorldId` and
  `NextEventSequence`).
