using System.Collections.Generic;
using NUnit.Framework;

namespace DungeonKeys.Tests
{
    /// <summary>Inventory-aware solver (35 pts) and defect checks (25 pts) on hand-built maps.</summary>
    public class SolverTests
    {
        // ---------- valid maps ----------
        [Test]
        public void ValidMap_ExitReachable_ZeroProblems()
        {
            var rep = Solver.Analyze(TestMaps.Valid5Room());
            Assert.IsTrue(rep.ExitReachable);
            Assert.AreEqual(0, rep.Problems.Count, rep.Summary());
            Assert.IsTrue(rep.LockNeeded[0], "Lock 0 must gate progress");
            Assert.IsTrue(rep.KeyReachable[0]);
        }

        [Test]
        public void ValidMap_Trace_PicksKeyBeforeOpeningLock()
        {
            var rep = Solver.Solve(TestMaps.Valid5Room());
            int pick = rep.Trace.FindIndex(s => s.Kind == StepKind.PickKey && s.Id == 0);
            int open = rep.Trace.FindIndex(s => s.Kind == StepKind.OpenLock && s.Id == 0);
            Assert.GreaterOrEqual(pick, 0);
            Assert.Greater(open, pick, "key must be picked up before the lock is opened");
            Assert.AreEqual(StepKind.Exit, rep.Trace[rep.Trace.Count - 1].Kind);
        }

        // ---------- inventory awareness ----------
        [Test]
        public void RevisitCase_InventoryAwareSolverSucceeds()
        {
            var rep = Solver.Analyze(TestMaps.RevisitCase());
            Assert.IsTrue(rep.ExitReachable, "must go to R2 for the key, return through R1, then open the door");
            Assert.AreEqual(0, rep.Problems.Count, rep.Summary());
            int r1Visits = rep.Trace.FindAll(s => s.Room == 1 && s.Kind == StepKind.Move).Count;
            Assert.AreEqual(2, r1Visits, "R1 must be entered twice (before and after getting the key)");
        }

        [Test]
        public void RevisitCase_RoomOnlyBfsFails()
        {
            Assert.IsFalse(NaiveRoomOnlyReachable(TestMaps.RevisitCase()),
                "a BFS that marks ROOMS visited cannot solve this map; this is why state = (room, keyMask)");
        }

        [Test]
        public void LockWithoutKey_ExitUnreachable()
        {
            var d = TestMaps.Valid5Room();
            d.Rooms[1].KeyId = -1;
            var rep = Solver.Analyze(d);
            Assert.IsFalse(rep.ExitReachable);
            Assert.IsTrue(rep.Has(ProblemCode.MissingKey, 0));
        }

        // ---------- defect A: trapped key ----------
        [Test]
        public void TrappedKey_ReportsTrappedKey_NotBypass()
        {
            var rep = Solver.Analyze(TestMaps.TrappedKey());
            Assert.IsFalse(rep.ExitReachable);
            Assert.IsFalse(rep.KeyReachable[0]);
            Assert.IsTrue(rep.Has(ProblemCode.TrappedKey, 0), rep.Summary());
            Assert.IsFalse(rep.Has(ProblemCode.BypassableLock), "a trapped key is NOT a bypass");
            Assert.IsFalse(rep.Has(ProblemCode.KeyUnreachable), "circularity check should upgrade the generic code");
        }

        [Test]
        public void TrappedKey_EvidenceShowsKeyReachableOnlyWithLockOpen()
        {
            var p = Solver.Analyze(TestMaps.TrappedKey()).Problems.Find(x => x.Code == ProblemCode.TrappedKey);
            Assert.IsNotNull(p);
            Assert.IsTrue(p.Evidence.Exists(s => s.Kind == StepKind.PickKey && s.Id == 0));
        }

        // ---------- defect B: bypassable lock ----------
        [Test]
        public void BypassableLock_ReportsBypass_NotTrappedKey()
        {
            var rep = Solver.Analyze(TestMaps.BypassableLock());
            Assert.IsTrue(rep.ExitReachable, "the map still solves, which is exactly what hides the defect");
            Assert.IsTrue(rep.KeyReachable[0]);
            Assert.IsTrue(rep.Has(ProblemCode.BypassableLock, 0), rep.Summary());
            Assert.IsFalse(rep.Has(ProblemCode.TrappedKey), "a bypass is NOT a trapped key");
            Assert.IsFalse(rep.LockNeeded[0]);
        }

        [Test]
        public void BypassableLock_EvidenceReachesExitWithoutCrossingLock()
        {
            var p = Solver.Analyze(TestMaps.BypassableLock()).Problems.Find(x => x.Code == ProblemCode.BypassableLock);
            Assert.IsNotNull(p);
            Assert.AreEqual(StepKind.Exit, p.Evidence[p.Evidence.Count - 1].Kind);
            Assert.IsFalse(p.Evidence.Exists(s => s.Kind == StepKind.OpenLock), "evidence route must not use the lock");
        }

        // ---------- distinguishing table ----------
        [Test]
        public void TheTwoDefectsProduceDifferentFingerprints()
        {
            var trap = Solver.Analyze(TestMaps.TrappedKey());
            var byp = Solver.Analyze(TestMaps.BypassableLock());
            Assert.AreNotEqual(trap.ExitReachable, byp.ExitReachable);
            Assert.AreNotEqual(trap.KeyReachable[0], byp.KeyReachable[0]);
            Assert.IsFalse(trap.Has(ProblemCode.BypassableLock));
            Assert.IsFalse(byp.Has(ProblemCode.TrappedKey));
        }

        // ---------- naive baseline used only to demonstrate why inventory matters ----------
        static bool NaiveRoomOnlyReachable(Dungeon d)
        {
            var seen = new bool[d.Rooms.Count];
            var q = new Queue<int>();
            uint keys = 0;
            seen[d.StartId] = true; q.Enqueue(d.StartId);
            while (q.Count > 0)
            {
                int r = q.Dequeue();
                if (d.Rooms[r].KeyId >= 0) keys |= 1u << d.Rooms[r].KeyId;
                foreach (var door in d.Doors)
                {
                    if (door.A != r && door.B != r) continue;
                    if (door.IsLocked && (keys & (1u << door.LockId)) == 0) continue;
                    int o = door.Other(r);
                    if (seen[o]) continue;   // <- the bug: a room is expanded only once
                    seen[o] = true; q.Enqueue(o);
                }
            }
            return seen[d.ExitId];
        }
    }
}
