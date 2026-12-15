# Generation rules

Code: [`DungeonGenerator.cs`](../Assets/Scripts/Gen/DungeonGenerator.cs). Verified by [`GeneratorTests.cs`](../Assets/Tests/EditMode/GeneratorTests.cs) over seeds 0-999.

| # | Rule | Where in code | Test |
|---|---|---|---|
| R1 | **Structure.** N rooms (default 12) on distinct grid cells, joined by a spanning tree (each room connects to its nearest earlier room) plus up to E extra loop edges (default 2). | `Generate`, "R1" blocks | `Structure_ConnectedWithTreePlusLoops` |
| R2 | **Endpoints.** Start is random. Exit is the room with the greatest graph distance from start, measured when it is chosen (before R6 may remove loop edges). | `Generate`, "R2" block | `Exit_IsFarthestRoomFromStart` (run with 0 loops, where nothing is removed) |
| R3 | **Lock placement.** Each lock goes on a door of the current start-to-exit shortest path, so every lock is meant to gate progress. | `TryPlaceLock` | `EveryLock_IsABridgeBetweenStartAndExit` |
| R4 | **Key ordering.** A key is placed only in a room the inventory-aware solver can reach while that lock is impassable, so the key is always findable before its lock. | `TryPlaceLock` (`BlockedLocks`) | `SeedSweep_EveryMapSolvesWithZeroProblems` |
| R5 | **One-to-one.** Key id = lock id. One lock per id. At most one key per room. | `TryPlaceLock` | `OneKeyPerLock_OneLockPerId_AtMostOneKeyPerRoom` |
| R6 | **No bypass.** Before locking a door, any unlocked loop edge on a detour around it is removed (never disconnecting the map). The locked door must then be a bridge between start and exit. | `MakeBridge` | `EveryLock_IsABridgeBetweenStartAndExit`, `EveryLock_IsNeeded_ByAblation` |
| R7 | **Determinism.** Only `System.Random(seed)`. Only `List` iteration (no `HashSet`/`Dictionary` ordering). No `UnityEngine.Random`. | whole file | `SameSeed_SameHash`, `SameSeed_SameText` |

## Reproducibility proof
`Dungeon.ComputeHash()` is a 64-bit FNV-1a over rooms, doors, keys and locks in list order. Same seed gives the same hash on every run (1000/1000 in [`Traces/results.md`](../Traces/results.md)).

| Seed | Hash |
|---|---|
| 1 | `daa9e9ba4b5d88bd` |
| 42 | `43f9d66f5f6345b3` |
| 1234 | `21bee81e47e877d3` |

## Known limits
- Up to 32 locks (keys are a `uint` bitmask).
- With very small grids or few rooms the generator may place fewer locks than requested; it never places a lock it cannot give a key.
