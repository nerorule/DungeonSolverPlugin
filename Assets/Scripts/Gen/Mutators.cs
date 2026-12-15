using System;
using System.Collections.Generic;

namespace DungeonKeys
{
    /// <summary>
    /// Inject a known defect into a VALID map. Each returns a modified clone, or null when the
    /// defect cannot be injected for that lock. Used by the mutation tests to prove the checks work.
    /// </summary>
    public static class Mutators
    {
        /// <summary>Defect A: move key `lockId` into a room that is only reachable through lock `lockId`.</summary>
        public static Dungeon TrapKeyBehindOwnLock(Dungeon valid, int lockId)
        {
            var d = valid.Clone();
            d.Name = valid.Name + $"_trapped_key_{lockId}";
            var blocked = Solver.Solve(d, new SolverOptions { BlockedLocks = 1u << lockId });
            int oldRoom = d.FindKeyRoom(lockId);
            if (oldRoom < 0) return null;
            for (int r = 0; r < d.Rooms.Count; r++)
            {
                if (blocked.RoomVisited[r] || d.Rooms[r].KeyId >= 0) continue; // must be behind the lock, and free
                d.Rooms[oldRoom].KeyId = -1;
                d.Rooms[r].KeyId = lockId;
                return d;
            }
            return null;
        }

        /// <summary>Defect B: add an unlocked door from the start side of lock `lockId` straight to the exit.</summary>
        public static Dungeon AddBypassAroundLock(Dungeon valid, int lockId, Random rng)
        {
            var d = valid.Clone();
            d.Name = valid.Name + $"_bypass_{lockId}";
            var blocked = Solver.Solve(d, new SolverOptions { BlockedLocks = 1u << lockId });
            if (blocked.RoomVisited[d.ExitId]) return null; // lock never gated the exit to begin with
            var startSide = new List<int>();
            for (int r = 0; r < d.Rooms.Count; r++) if (blocked.RoomVisited[r]) startSide.Add(r);
            int from = startSide[rng.Next(startSide.Count)];
            d.Doors.Add(new Door(from, d.ExitId));
            return d;
        }
    }
}
