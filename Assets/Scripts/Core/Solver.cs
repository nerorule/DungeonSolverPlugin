using System.Collections.Generic;

namespace DungeonKeys
{
    /// <summary>Lets the checks re-run the solver with a lock forced open or forced impassable.</summary>
    public sealed class SolverOptions
    {
        public uint OpenLocks;     // bit k set: lock k can always be crossed
        public uint BlockedLocks;  // bit k set: lock k can never be crossed (wins over OpenLocks)
        public int MaxStates = 2_000_000;
    }

    /// <summary>
    /// Inventory-aware solver. A search state is (room, keyMask), NOT just a room:
    /// standing in the same room with a different set of keys is a different situation.
    /// </summary>
    public static class Solver
    {
        static long Encode(int room, uint mask) => ((long)room << 32) | mask;
        static int RoomOf(long s) => (int)(s >> 32);
        static uint MaskOf(long s) => (uint)(s & 0xFFFFFFFFL);
        static uint KeyBit(Room r) => r.KeyId >= 0 && r.KeyId < 32 ? 1u << r.KeyId : 0u;

        static bool CanCross(Door door, uint mask, SolverOptions o)
        {
            if (door.LockId < 0) return true;
            if (door.LockId >= 32) return false;
            uint bit = 1u << door.LockId;
            if ((o.BlockedLocks & bit) != 0) return false;
            if ((o.OpenLocks & bit) != 0) return true;
            return (mask & bit) != 0;
        }

        /// <summary>BFS over (room, keyMask). Explores everything reachable and records the shortest exit trace.</summary>
        public static SolveReport Solve(Dungeon d, SolverOptions opt = null)
        {
            opt = opt ?? new SolverOptions();
            var rep = new SolveReport { Map = d };
            int n = d.Rooms.Count;
            rep.RoomVisited = new bool[n];
            rep.FirstState = new long[n];
            var adj = d.BuildAdjacency();
            var parent = new Dictionary<long, (long prev, int door)>();
            var queue = new Queue<long>();

            long start = Encode(d.StartId, KeyBit(d.Rooms[d.StartId]));
            parent[start] = (-1, -1);
            queue.Enqueue(start);
            rep.RoomVisited[d.StartId] = true;
            rep.FirstState[d.StartId] = start;
            long exitState = -1;

            while (queue.Count > 0 && parent.Count <= opt.MaxStates)
            {
                long s = queue.Dequeue();
                int room = RoomOf(s);
                uint mask = MaskOf(s);
                if (room == d.ExitId && exitState < 0) exitState = s;

                foreach (int di in adj[room])
                {
                    var door = d.Doors[di];
                    if (!CanCross(door, mask, opt)) continue;
                    int next = door.Other(room);
                    long ns = Encode(next, mask | KeyBit(d.Rooms[next])); // entering a room picks up its key
                    if (parent.ContainsKey(ns)) continue;
                    parent[ns] = (s, di);
                    queue.Enqueue(ns);
                    if (!rep.RoomVisited[next]) { rep.RoomVisited[next] = true; rep.FirstState[next] = ns; }
                }
            }

            rep.StatesExplored = parent.Count;
            rep.Parent = parent;
            rep.ExitReachable = exitState >= 0;
            if (rep.ExitReachable) rep.Trace = BuildTrace(rep, exitState, true);
            return rep;
        }

        /// <summary>Trace to the first state in which the player stood in the given room.</summary>
        public static List<TraceStep> TraceToRoom(SolveReport rep, int roomId)
        {
            if (rep.RoomVisited == null || !rep.RoomVisited[roomId]) return new List<TraceStep>();
            return BuildTrace(rep, rep.FirstState[roomId], roomId == rep.Map.ExitId);
        }

        static List<TraceStep> BuildTrace(SolveReport rep, long endState, bool endsAtExit)
        {
            var d = rep.Map;
            var links = new List<(long prev, long cur, int door)>();
            for (long cur = endState; ; )
            {
                var p = rep.Parent[cur];
                if (p.prev < 0) break;
                links.Add((p.prev, cur, p.door));
                cur = p.prev;
            }
            links.Reverse();

            var steps = new List<TraceStep>();
            int sr = d.StartId;
            steps.Add(new TraceStep { Kind = StepKind.Start, Room = sr, Text = $"Start in R{sr}" });
            if (d.Rooms[sr].KeyId >= 0)
                steps.Add(new TraceStep { Kind = StepKind.PickKey, Room = sr, Id = d.Rooms[sr].KeyId, Text = $"Pick up Key {d.Rooms[sr].KeyId} in R{sr}" });

            uint opened = 0;
            foreach (var (prev, cur, di) in links)
            {
                var door = d.Doors[di];
                int from = RoomOf(prev), to = RoomOf(cur);
                if (door.IsLocked && door.LockId < 32 && (opened & (1u << door.LockId)) == 0)
                {
                    opened |= 1u << door.LockId;
                    steps.Add(new TraceStep { Kind = StepKind.OpenLock, Room = from, DoorIndex = di, Id = door.LockId,
                        Text = $"Open Lock {door.LockId} (door R{door.A}-R{door.B}) with Key {door.LockId}" });
                }
                steps.Add(new TraceStep { Kind = StepKind.Move, Room = to, FromRoom = from, DoorIndex = di, Text = $"Move R{from} -> R{to}" });
                uint gained = MaskOf(cur) & ~MaskOf(prev);
                if (gained != 0)
                    steps.Add(new TraceStep { Kind = StepKind.PickKey, Room = to, Id = d.Rooms[to].KeyId, Text = $"Pick up Key {d.Rooms[to].KeyId} in R{to}" });
            }
            if (endsAtExit)
                steps.Add(new TraceStep { Kind = StepKind.Exit, Room = d.ExitId, Text = $"Reach EXIT R{d.ExitId}" });
            return steps;
        }

        /// <summary>
        /// Full validation: baseline solve plus the three defect checks.
        ///  Check 1 "Key reachability"   : key room never visited in the baseline run.
        ///  Check 2 "Circularity"        : re-run with the key's own lock forced OPEN; if the key room is now
        ///                                 visited, the key can only be reached through its own lock (TRAPPED_KEY).
        ///  Check 3 "Ablation"           : re-run with a lock forced IMPASSABLE; if the exit is still reachable,
        ///                                 the lock gates nothing (BYPASSABLE_LOCK).
        /// </summary>
        public static SolveReport Analyze(Dungeon d)
        {
            var rep = Solve(d);
            var lockIds = new SortedSet<int>();
            var keyRooms = new Dictionary<int, List<int>>();
            foreach (var door in d.Doors) if (door.IsLocked) lockIds.Add(door.LockId);
            foreach (var room in d.Rooms)
                if (room.KeyId >= 0)
                {
                    if (!keyRooms.ContainsKey(room.KeyId)) keyRooms[room.KeyId] = new List<int>();
                    keyRooms[room.KeyId].Add(room.Id);
                }
            rep.LockIds.AddRange(lockIds);

            if (!rep.ExitReachable)
                rep.Problems.Add(new Problem { Code = ProblemCode.ExitUnreachable, Check = "Baseline solve",
                    RoomId = d.ExitId, Message = $"EXIT R{d.ExitId} cannot be reached from START R{d.StartId} with any sequence of keys." });

            foreach (int id in new List<int>(keyRooms.Keys))
                if (keyRooms[id].Count > 1)
                    rep.Problems.Add(new Problem { Code = ProblemCode.DuplicateKey, Check = "Key existence", KeyId = id,
                        Message = $"Key {id} exists in {keyRooms[id].Count} rooms; the rules require exactly one key per lock." });

            foreach (int id in lockIds)
            {
                if (id >= SolveReport.MaxIds)
                {
                    rep.Problems.Add(new Problem { Code = ProblemCode.InvalidId, Check = "Id range", LockId = id,
                        Message = $"Lock id {id} is out of range (max {SolveReport.MaxIds - 1})." });
                    continue;
                }
                uint bit = 1u << id;
                int doorIdx = d.FindLockDoor(id);
                var door = d.Doors[doorIdx];
                rep.LockReachable[id] = rep.RoomVisited[door.A] || rep.RoomVisited[door.B];

                // ---- key existence ----
                if (!keyRooms.ContainsKey(id))
                {
                    rep.Problems.Add(new Problem { Code = ProblemCode.MissingKey, Check = "Key existence", LockId = id, DoorIndex = doorIdx,
                        Message = $"Lock {id} (door R{door.A}-R{door.B}) has no matching key anywhere in the dungeon." });
                }
                else
                {
                    int keyRoom = keyRooms[id][0];
                    rep.KeyReachable[id] = rep.RoomVisited[keyRoom];

                    // ---- Check 1: key reachability ----
                    if (!rep.KeyReachable[id])
                    {
                        // ---- Check 2: circularity (force its own lock open) ----
                        var open = Solve(d, new SolverOptions { OpenLocks = bit });
                        if (open.RoomVisited[keyRoom])
                        {
                            var evidence = TraceToRoom(open, keyRoom);
                            foreach (var st in evidence)   // this run FORCED the lock open: say so, don't pretend a key was used
                                if (st.Kind == StepKind.OpenLock)
                                    st.Text = $"[check] Lock {st.Id} forced OPEN (door R{d.Doors[st.DoorIndex].A}-R{d.Doors[st.DoorIndex].B}), no key used";
                            rep.Problems.Add(new Problem { Code = ProblemCode.TrappedKey, Check = "Key reachability + Circularity",
                                LockId = id, KeyId = id, RoomId = keyRoom, DoorIndex = doorIdx,
                                Evidence = evidence,
                                Message = $"Key {id} (in R{keyRoom}) is trapped behind its own Lock {id} (door R{door.A}-R{door.B}): " +
                                          $"unreachable normally, but reachable once Lock {id} is treated as open." });
                        }
                        else
                        {
                            rep.Problems.Add(new Problem { Code = ProblemCode.KeyUnreachable, Check = "Key reachability",
                                LockId = id, KeyId = id, RoomId = keyRoom, DoorIndex = doorIdx,
                                Message = $"Key {id} (in R{keyRoom}) can never be picked up, even with Lock {id} open (blocked by something else)." });
                        }
                    }
                }

                // ---- Check 3: ablation (force the lock impassable) ----
                if (rep.ExitReachable)
                {
                    var blocked = Solve(d, new SolverOptions { BlockedLocks = bit });
                    rep.LockNeeded[id] = !blocked.ExitReachable;
                    if (blocked.ExitReachable)
                    {
                        rep.Problems.Add(new Problem { Code = ProblemCode.BypassableLock, Check = "Ablation (lock blocked)",
                            LockId = id, DoorIndex = doorIdx, Evidence = blocked.Trace,
                            Message = $"Lock {id} (door R{door.A}-R{door.B}) is bypassable: with it blocked the exit is still reachable via {RouteOf(blocked.Trace)}." });
                    }
                }
            }

            foreach (var kv in keyRooms)
                if (!lockIds.Contains(kv.Key))
                    rep.Problems.Add(new Problem { Code = ProblemCode.UnusedKey, Severity = Severity.Warning, Check = "Key existence",
                        KeyId = kv.Key, RoomId = kv.Value[0],
                        Message = $"Key {kv.Key} (in R{kv.Value[0]}) opens no lock." });

            return rep;
        }

        static string RouteOf(List<TraceStep> trace)
        {
            var rooms = new List<string>();
            foreach (var s in trace)
            {
                if (s.Kind == StepKind.Start) rooms.Add("R" + s.Room);
                else if (s.Kind == StepKind.Move) rooms.Add("R" + s.Room);
            }
            return string.Join(" -> ", rooms);
        }
    }
}
