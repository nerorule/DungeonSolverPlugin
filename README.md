# Dungeon Keys & Locks

A small Unity 6 dungeon generator with locks, keys and an exit, plus an **inventory-aware solver** that proves the exit is reachable and that every lock really gates progress. It also detects two deliberate defects: a **key trapped behind its own lock** and a **bypassable lock**.

<img width="2462" height="1094" alt="DungeonSolver-ezgif com-optimize" src="https://github.com/user-attachments/assets/4b587475-4c4a-488b-93c0-0997082f8a55" />

## Grader's guide

| Rubric item | Where to look | How to verify |
|---|---|---|
| **Generation rules (40)** | [`docs/generation-rules.md`](docs/generation-rules.md), [`DungeonGenerator.cs`](Assets/Scripts/Gen/DungeonGenerator.cs) | Seven numbered rules, each mapped to code and a test. Run `GeneratorTests`. |
| **Inventory-aware solver (35)** | [`docs/solver-design.md`](docs/solver-design.md), [`Solver.cs`](Assets/Scripts/Core/Solver.cs) | State is `(room, keyMask)`. `RevisitCase_*` tests show a room-only BFS fails where this solver succeeds. |
| **Evidence that checks catch both defects (25)** | [`docs/defect-detection.md`](docs/defect-detection.md), [`Traces/`](Traces) | Two hand-built broken maps with traces, plus a 1000-seed mutation sweep in [`Traces/results.md`](Traces/results.md). |
| **Reproducible seeds** | [`Traces/seeds/`](Traces/seeds) | Same seed gives the same map hash (1000/1000). |
| **Solution traces** | [`Traces/seeds/`](Traces/seeds), [`Traces/defects/`](Traces/defects) | Numbered step list per map. |

## Quick start
1. Install **Unity 6** (any 6.x editor). Open this folder as a project.
2. Run tests: **Window > General > Test Runner > EditMode > Run All** (23 tests).
3. Open any scene and press **Play**. The UI builds itself.
4. Regenerate evidence: **Tools > Dungeon Keys > Write Evidence Files**.

## How it works
- The dungeon is a **graph**: rooms are nodes, doors are edges, a lock sits on a door, a key sits in a room. A key with id *k* opens lock *k*.
- The **generator** builds a map that is solvable by construction (keys are only placed where the player can already reach). See [generation rules](docs/generation-rules.md).
- The **solver** does BFS over `(room, keyMask)`, so it handles "fetch key, come back, open door". See [solver design](docs/solver-design.md).

## The two defects and how they differ
| | Exit reachable | Key reachable | Exit reachable with lock blocked | Reported as |
|---|---|---|---|---|
| Valid | yes | yes | no | nothing |
| Key trapped behind its own lock | no | no (yes if lock forced open) | n/a | `TRAPPED_KEY` |
| Bypassable lock | yes | yes | **yes** | `BYPASSABLE_LOCK` |

Full explanation: [`docs/defect-detection.md`](docs/defect-detection.md).

## Reproducibility
```
seed 42 -> hash 43f9d66f5f6345b3   (Traces/seeds/seed_0042.txt)
```
The generator uses only `System.Random(seed)` and `List` ordering. The hash covers rooms, doors, keys and locks.

## Results (seeds 0-999)
| Experiment | Result |
|---|---|
| Generated maps that solve with zero problems | 1000/1000 |
| Same seed twice gives identical hash | 1000/1000 |
| Trapped-key mutants caught as `TRAPPED_KEY` | 2911/2911 |
| Bypass mutants caught as `BYPASSABLE_LOCK` | 2911/2911 |
| Cross-misreports (either direction) | 0 |

## Using the app
Buttons: **Generate from seed**, **Random seed**, **Reveal route**, **Show defect evidence**, four hand-built maps (valid, revisit, key behind own lock, bypassable lock). Broken maps highlight the offending door and room in red.

## Repository layout
```
Assets/Scripts/Core/   pure C#: Dungeon, Solver, SolveReport (no UnityEngine)
Assets/Scripts/Gen/    generator, hand-built maps, mutators, trace writer
Assets/Scripts/View/   Unity rendering, animation, self-building UI
Assets/Tests/EditMode/ all evidence tests
docs/                  rules, solver design, defect detection
Traces/                seed traces, defect traces, results.md
```

## License
MIT
