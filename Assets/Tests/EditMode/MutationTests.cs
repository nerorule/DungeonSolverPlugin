using System;
using NUnit.Framework;

namespace DungeonKeys.Tests
{
    /// <summary>Inject each defect into every valid generated map; the EXPECTED check must fire and the OTHER must not.</summary>
    public class MutationTests
    {
        const int Seeds = 1000;

        [Test]
        public void TrappedKeyMutants_AreCaughtByCircularityCheck_AndNeverAsBypass()
        {
            int mutants = 0;
            for (int s = 0; s < Seeds; s++)
            {
                var valid = DungeonGenerator.Generate(s);
                foreach (int l in Solver.Analyze(valid).LockIds)
                {
                    var m = Mutators.TrapKeyBehindOwnLock(valid, l);
                    if (m == null) continue;
                    mutants++;
                    var rep = Solver.Analyze(m);
                    Assert.IsTrue(rep.Has(ProblemCode.TrappedKey, l), $"seed {s} lock {l}: {rep.Summary()}");
                    Assert.IsFalse(rep.Has(ProblemCode.BypassableLock, l), $"seed {s} lock {l} misreported as bypass");
                }
            }
            Assert.Greater(mutants, 500);
        }

        [Test]
        public void BypassMutants_AreCaughtByAblationCheck_AndNeverAsTrappedKey()
        {
            int mutants = 0;
            for (int s = 0; s < Seeds; s++)
            {
                var valid = DungeonGenerator.Generate(s);
                var rng = new Random(s);
                foreach (int l in Solver.Analyze(valid).LockIds)
                {
                    var m = Mutators.AddBypassAroundLock(valid, l, rng);
                    if (m == null) continue;
                    mutants++;
                    var rep = Solver.Analyze(m);
                    Assert.IsTrue(rep.Has(ProblemCode.BypassableLock, l), $"seed {s} lock {l}: {rep.Summary()}");
                    Assert.IsFalse(rep.Has(ProblemCode.TrappedKey, l), $"seed {s} lock {l} misreported as trapped key");
                }
            }
            Assert.Greater(mutants, 500);
        }

        [Test]
        public void EvidenceBuilder_Stats_AreAllCaught()
        {
            var s = EvidenceBuilder.Measure(200);
            Assert.AreEqual(s.Seeds, s.ValidMaps);
            Assert.AreEqual(s.TrapMutants, s.TrapCaught);
            Assert.AreEqual(s.BypassMutants, s.BypassCaught);
            Assert.AreEqual(0, s.TrapMisfires);
            Assert.AreEqual(0, s.BypassMisfires);
        }
    }
}
