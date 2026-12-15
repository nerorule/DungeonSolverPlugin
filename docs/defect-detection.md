# How the checks tell the two defects apart

Both defects make a lock misbehave, but they leave different fingerprints. Code: `Solver.Analyze`. Hand-built examples: [`TestMaps.cs`](../Assets/Scripts/Gen/TestMaps.cs).

## The three checks
1. **Key reachability.** Run the normal solve. If the room holding Key *k* was never visited, the key is unreachable.
2. **Circularity.** Re-run with Lock *k* forced **open**. If the key room is now visited, the only route to the key goes through its own lock. Report `TRAPPED_KEY`. If it is still unreachable, report the generic `KEY_UNREACHABLE` instead.
3. **Ablation.** Re-run with Lock *l* forced **impassable**. If the exit is still reachable, the lock gates nothing. Report `BYPASSABLE_LOCK`, with the ablated run's route as evidence.

## Fingerprints
| | Exit reachable (normal run) | Key reachable | Exit reachable with lock blocked | Report |
|---|---|---|---|---|
| Valid map | yes | yes | **no** (lock is needed) | none |
| Key trapped behind own lock | no | **no** (yes if lock forced open) | not run (baseline already fails) | `TRAPPED_KEY` |
| Bypassable lock | yes | yes | **yes** | `BYPASSABLE_LOCK` |

The two are caught by different checks: a trapped key by checks 1 and 2, a bypass only by check 3. A bypassable map solves normally, which is exactly why it needs its own check. Blocking a lock can only remove routes, so ablation proves nothing when the baseline already fails; that is why a trapped-key map never also reports a bypass.

## Hand-built maps
| Map | Trace | Result |
|---|---|---|
| `trapped_key` | [`Traces/defects/trapped_key.txt`](../Traces/defects/trapped_key.txt) | `EXIT_UNREACHABLE` + `TRAPPED_KEY`, evidence shows the key is reachable only with the lock forced open |
| `bypassable_lock` | [`Traces/defects/bypassable_lock.txt`](../Traces/defects/bypassable_lock.txt) | `BYPASSABLE_LOCK`, evidence route R0 -> R4 -> R3 reaches the exit without the lock |

## Mutation evidence
`Mutators.cs` injects each defect into every valid generated map. From [`Traces/results.md`](../Traces/results.md) (seeds 0-999):

| Mutation | Caught by expected check | Wrongly also flagged as the other defect |
|---|---|---|
| Key moved behind its own lock | 2911/2911 as `TRAPPED_KEY` | 0 |
| Extra door around a lock | 2911/2911 as `BYPASSABLE_LOCK` | 0 |
