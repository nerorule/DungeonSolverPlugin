using System.Collections.Generic;
using NUnit.Framework;

namespace DungeonKeys.Tests
{
    /// <summary>Generation rules (40 pts): one test per numbered rule, plus the seed sweep.</summary>
    public class GeneratorTests
    {
        const int SweepSeeds = 1000;

        [Test] // R7
        public void SameSeed_SameHash()
        {
            foreach (int seed in new[] { 0, 1, 42, 1234, 99999 })
                Assert.AreEqual(DungeonGenerator.Generate(seed).ComputeHash(), DungeonGenerator.Generate(seed).ComputeHash());
        }

        [Test] // R7
        public void SameSeed_SameText()
        {
            Assert.AreEqual(DungeonGenerator.Generate(42).ToText(), DungeonGenerator.Generate(42).ToText());
        }

        [Test]
        public void DifferentSeeds_MostlyDifferentMaps()
        {
            var hashes = new HashSet<string>();
            for (int s = 0; s < 200; s++) hashes.Add(DungeonGenerator.Generate(s).ComputeHash());
            Assert.Greater(hashes.Count, 190);
        }

        [Test] // R1
        public void Structure_ConnectedWithTreePlusLoops()
        {
            for (int s = 0; s < SweepSeeds; s++)
            {
                var d = DungeonGenerator.Generate(s);
                Assert.AreEqual(12, d.Rooms.Count);
                Assert.GreaterOrEqual(d.Doors.Count, d.Rooms.Count - 1, $"seed {s}");
                Assert.LessOrEqual(d.Doors.Count, d.Rooms.Count - 1 + 2, $"seed {s}");
                Assert.IsTrue(Reach(d, -1).TrueForAll(b => b), $"seed {s} not connected");
            }
        }

        // R2 is evaluated when the exit is chosen, BEFORE rule 6 may delete loop edges.
        // With no loops nothing is ever deleted, so the final map must satisfy it exactly.
        [Test] // R2
        public void Exit_IsFarthestRoomFromStart()
        {
            var noLoops = new GenParams { ExtraLoops = 0 };
            for (int s = 0; s < SweepSeeds; s++)
            {
                var d = DungeonGenerator.Generate(s, noLoops);
                Assert.AreNotEqual(d.StartId, d.ExitId);
                var dist = Dist(d);
                foreach (int x in dist) Assert.LessOrEqual(x, dist[d.ExitId], $"seed {s}");
            }
        }

        [Test] // R3 + R6
        public void EveryLock_IsABridgeBetweenStartAndExit()
        {
            for (int s = 0; s < SweepSeeds; s++)
            {
                var d = DungeonGenerator.Generate(s);
                for (int i = 0; i < d.Doors.Count; i++)
                    if (d.Doors[i].IsLocked)
                        Assert.IsFalse(Reach(d, i)[d.ExitId], $"seed {s}: door {i} is locked but exit is reachable around it");
            }
        }

        [Test] // R5
        public void OneKeyPerLock_OneLockPerId_AtMostOneKeyPerRoom()
        {
            for (int s = 0; s < SweepSeeds; s++)
            {
                var d = DungeonGenerator.Generate(s);
                var locks = new List<int>(); var keys = new List<int>();
                foreach (var door in d.Doors) if (door.IsLocked) locks.Add(door.LockId);
                foreach (var room in d.Rooms) if (room.KeyId >= 0) keys.Add(room.KeyId);
                locks.Sort(); keys.Sort();
                CollectionAssert.AreEqual(locks, keys, $"seed {s}");
                CollectionAssert.AllItemsAreUnique(locks, $"seed {s}");
            }
        }

        [Test]
        public void GeneratorPlacesLocks()
        {
            int total = 0;
            for (int s = 0; s < SweepSeeds; s++)
                foreach (var door in DungeonGenerator.Generate(s).Doors) if (door.IsLocked) total++;
            Assert.Greater(total, SweepSeeds * 2, "expected about 3 locks per map on average");
        }

        [Test] // the headline result
        public void SeedSweep_EveryMapSolvesWithZeroProblems()
        {
            int bad = 0; string first = null;
            for (int s = 0; s < SweepSeeds; s++)
            {
                var rep = Solver.Analyze(DungeonGenerator.Generate(s));
                if (!rep.IsValid || rep.Problems.Count > 0) { bad++; if (first == null) first = $"seed {s}: {rep.Summary()}"; }
            }
            Assert.AreEqual(0, bad, first);
        }

        [Test]
        public void EveryLock_IsNeeded_ByAblation()
        {
            for (int s = 0; s < SweepSeeds; s++)
            {
                var rep = Solver.Analyze(DungeonGenerator.Generate(s));
                foreach (int l in rep.LockIds) Assert.IsTrue(rep.LockNeeded[l] && rep.KeyReachable[l], $"seed {s} lock {l}");
            }
        }

        // ---------- helpers ----------
        static List<bool> Reach(Dungeon d, int skipDoor)
        {
            var seen = new bool[d.Rooms.Count];
            var q = new Queue<int>(); seen[d.StartId] = true; q.Enqueue(d.StartId);
            while (q.Count > 0)
            {
                int r = q.Dequeue();
                for (int i = 0; i < d.Doors.Count; i++)
                {
                    if (i == skipDoor || (d.Doors[i].A != r && d.Doors[i].B != r)) continue;
                    int o = d.Doors[i].Other(r);
                    if (!seen[o]) { seen[o] = true; q.Enqueue(o); }
                }
            }
            return new List<bool>(seen);
        }

        static int[] Dist(Dungeon d)
        {
            var dist = new int[d.Rooms.Count];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var q = new Queue<int>(); dist[d.StartId] = 0; q.Enqueue(d.StartId);
            while (q.Count > 0)
            {
                int r = q.Dequeue();
                foreach (var door in d.Doors)
                {
                    if (door.A != r && door.B != r) continue;
                    int o = door.Other(r);
                    if (dist[o] < 0) { dist[o] = dist[r] + 1; q.Enqueue(o); }
                }
            }
            return dist;
        }
    }
}
