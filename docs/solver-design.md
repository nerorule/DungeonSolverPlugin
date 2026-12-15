# Inventory-aware solver

Code: [`Solver.cs`](../Assets/Scripts/Core/Solver.cs). Tests: [`SolverTests.cs`](../Assets/Tests/EditMode/SolverTests.cs).

## State
A search state is **(room, keyMask)**, not just a room. `keyMask` is a `uint`; bit *k* means "holding Key *k*".

## Transitions (BFS)
1. From a state, take each door touching the room.
2. Cross it if it is unlocked, or its lock bit is in `keyMask`.
3. On entering a room, OR that room's key bit into the mask.
4. Skip states already seen. Store a parent pointer (previous state, door used) for every new state.

The exit is reachable if any visited state has `room == exit`. Walking parent pointers back from that state gives the solution trace (move, pick up key, open lock, reach exit). The same step list is written to `Traces/` and replayed by the "Reveal route" button.

## Why room-only BFS fails
Map `revisit_case`: `R0(start) - R1 =Lock0= R3(exit)`, and `R1 - R2[Key0]`.
The player must go R0 -> R1 -> R2 (get the key), return R2 -> R1, then open the door. A BFS that marks *rooms* visited expands R1 once, with no key, and never again. Test `RevisitCase_RoomOnlyBfsFails` runs exactly that naive BFS and shows it fails; `RevisitCase_InventoryAwareSolverSucceeds` shows ours succeeds and enters R1 twice.

## Solver options (used by the checks)
- `OpenLocks`: lock treated as always crossable.
- `BlockedLocks`: lock treated as impassable.

## Report
`SolveReport` holds `ExitReachable`, `Trace`, `KeyReachable[k]`, `LockReachable[l]`, `LockNeeded[l]`, and a `Problems` list. Each problem has a code, a message, the check that produced it, and optional evidence (a trace from the proving run).

## Complexity
At most rooms x 2^keys states; with the generator's default of 12 rooms and 3 locks that is at most 96.
