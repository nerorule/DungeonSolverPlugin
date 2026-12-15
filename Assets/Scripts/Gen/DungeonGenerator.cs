using System;
using System.Collections.Generic;

namespace DungeonKeys
{
    /// <summary>
    /// Solvable-by-construction generator. Rules (see docs/generation-rules.md):
    ///  R1 Structure     : N rooms = spanning tree + up to E extra loop edges.
    ///  R2 Endpoints     : random start; exit = room with the greatest graph distance from start,
    ///                     measured when chosen (before rule 6 trims any loop edges).
    ///  R3 Lock placement: each lock goes on a door of the current start->exit path.
    ///  R4 Key ordering  : a lock's key is placed only in rooms the inventory-aware solver can reach
    ///                     while that lock is impassable (so the key is always found before its lock).
    ///  R5 One-to-one    : key id == lock id, one lock per id, at most one key per room.
    ///  R6 No bypass     : the lock door must be a bridge (cut edge) between start and exit; if a loop
    ///                     edge offers a detour, an unlocked loop edge on that detour is removed first.
    ///  R7 Determinism   : only System.Random(seed); only List iteration; no HashSet/Dictionary iteration.
    /// </summary>
    public static class DungeonGenerator
    {
        public static Dungeon Generate(int seed, GenParams p = null)
        {
            p = p ?? new GenParams();
            var rng = new Random(seed);
            int cells = p.GridWidth * p.GridHeight;
            int n = Math.Min(p.RoomCount, cells);
            var d = new Dungeon { Name = $"seed_{seed}", Seed = seed };

            // ---- R1: rooms on distinct grid cells ----
            var cellList = new List<int>();
            for (int i = 0; i < cells; i++) cellList.Add(i);
            Shuffle(cellList, rng);
            for (int i = 0; i < n; i++)
                d.Rooms.Add(new Room { Id = i, X = cellList[i] % p.GridWidth, Y = cellList[i] / p.GridWidth });

            // ---- R1: spanning tree (each room joins its nearest earlier room) ----
            for (int i = 1; i < n; i++)
            {
                int best = 0, bestDist = int.MaxValue;
                for (int j = 0; j < i; j++)
                {
                    int dist = Manhattan(d.Rooms[i], d.Rooms[j]);
                    if (dist < bestDist) { bestDist = dist; best = j; }
                }
                d.Doors.Add(new Door(i, best));
            }

            // ---- R1: extra loop edges between close rooms ----
            var loopCandidates = new List<int[]>();
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (Manhattan(d.Rooms[i], d.Rooms[j]) <= 2 && !HasDoor(d, i, j))
                        loopCandidates.Add(new[] { i, j });
            Shuffle(loopCandidates, rng);
            for (int k = 0; k < p.ExtraLoops && k < loopCandidates.Count; k++)
                d.Doors.Add(new Door(loopCandidates[k][0], loopCandidates[k][1], -1, true));

            // ---- R2: start and farthest exit ----
            d.StartId = rng.Next(n);
            var dist0 = Distances(d, d.StartId);
            int exit = d.StartId;
            for (int i = 0; i < n; i++) if (dist0[i] > dist0[exit]) exit = i;
            d.ExitId = exit;
            d.Rooms[d.StartId].IsStart = true;
            d.Rooms[d.ExitId].IsExit = true;

            // ---- R3-R6: locks and keys ----
            for (int lockId = 0; lockId < p.LockCount; lockId++)
                if (!TryPlaceLock(d, lockId, rng)) break;

            return d;
        }

        static bool TryPlaceLock(Dungeon d, int lockId, Random rng)
        {
            var path = ShortestPathDoors(d, null);                    // R3: doors on the start->exit path
            var candidates = new List<int>();
            foreach (int di in path) if (!d.Doors[di].IsLocked) candidates.Add(di);
            Shuffle(candidates, rng);

            foreach (var door0 in ToDoorList(d, candidates))
            {
                if (!MakeBridge(d, door0, rng)) continue;             // R6
                door0.LockId = lockId;
                var region = Solver.Solve(d, new SolverOptions { BlockedLocks = 1u << lockId });

                var rooms = new List<int>();                          // R4: rooms reachable before this lock exists
                for (int r = 0; r < d.Rooms.Count; r++)
                    if (region.RoomVisited[r] && d.Rooms[r].KeyId < 0 && !d.Rooms[r].IsExit) rooms.Add(r);
                var nonStart = rooms.FindAll(r => r != d.StartId);
                var pool = nonStart.Count > 0 ? nonStart : rooms;
                if (pool.Count == 0) { door0.LockId = -1; continue; }

                d.Rooms[pool[rng.Next(pool.Count)]].KeyId = lockId;   // R5
                return true;
            }
            return false;
        }

        /// <summary>R6. Ensure `door` is a bridge between start and exit by deleting unlocked loop edges on detours.</summary>
        static bool MakeBridge(Dungeon d, Door door, Random rng)
        {
            for (int guard = 0; guard < 16; guard++)
            {
                var detour = ShortestPathDoors(d, door);
                if (detour == null) return true;                      // already a bridge
                var removable = new List<int>();
                foreach (int di in detour)
                    if (d.Doors[di].IsLoop && !d.Doors[di].IsLocked) removable.Add(di);
                Shuffle(removable, rng);
                bool removed = false;
                foreach (int di in removable)
                {
                    var f = d.Doors[di];
                    if (f == door) continue;
                    d.Doors.Remove(f);
                    if (IsConnected(d)) { removed = true; break; }    // never disconnect the dungeon
                    d.Doors.Add(f);                                   // undo (order only matters for determinism, which is preserved)
                }
                if (!removed) return false;
            }
            return false;
        }

        // ---------- graph helpers (List-based, deterministic) ----------
        static int Manhattan(Room a, Room b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

        static bool HasDoor(Dungeon d, int a, int b)
        {
            foreach (var x in d.Doors) if ((x.A == a && x.B == b) || (x.A == b && x.B == a)) return true;
            return false;
        }

        static List<Door> ToDoorList(Dungeon d, List<int> idx)
        {
            var l = new List<Door>();
            foreach (int i in idx) l.Add(d.Doors[i]);
            return l;
        }

        static int[] Distances(Dungeon d, int from)
        {
            var dist = new int[d.Rooms.Count];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var adj = d.BuildAdjacency();
            var q = new Queue<int>();
            dist[from] = 0; q.Enqueue(from);
            while (q.Count > 0)
            {
                int r = q.Dequeue();
                foreach (int di in adj[r])
                {
                    int o = d.Doors[di].Other(r);
                    if (dist[o] < 0) { dist[o] = dist[r] + 1; q.Enqueue(o); }
                }
            }
            return dist;
        }

        /// <summary>Door indices of a shortest start->exit path ignoring locks, optionally without one door. Null if none.</summary>
        static List<int> ShortestPathDoors(Dungeon d, Door without)
        {
            var adj = d.BuildAdjacency();
            var prevDoor = new int[d.Rooms.Count];
            var seen = new bool[d.Rooms.Count];
            var q = new Queue<int>();
            seen[d.StartId] = true; q.Enqueue(d.StartId);
            while (q.Count > 0)
            {
                int r = q.Dequeue();
                foreach (int di in adj[r])
                {
                    if (d.Doors[di] == without) continue;
                    int o = d.Doors[di].Other(r);
                    if (seen[o]) continue;
                    seen[o] = true; prevDoor[o] = di; q.Enqueue(o);
                }
            }
            if (!seen[d.ExitId]) return null;
            var path = new List<int>();
            for (int r = d.ExitId; r != d.StartId; r = d.Doors[prevDoor[r]].Other(r)) path.Add(prevDoor[r]);
            path.Reverse();
            return path;
        }

        static bool IsConnected(Dungeon d)
        {
            var dist = Distances(d, 0);
            foreach (int x in dist) if (x < 0) return false;
            return true;
        }

        static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }
    }
}
