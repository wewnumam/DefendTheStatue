using System.Collections.Generic;
using NUnit.Framework;
using ProjectTA.Module.GameFlow;
using ProjectTA.Utility;

namespace ProjectTA.Tests.EditMode
{
    /// <summary>
    /// The balance pass 2 spawn budget: 37 / 50 / 60 / 97 / 130 per phase (374 a run), FSA 40 % fixed
    /// and ASA 60 % bent by the adaptive scores, paced evenly across each phase's window.
    /// </summary>
    public class SpawnQuotaTests
    {
        private readonly List<EnumManager.MonsterKind> _plan = new List<EnumManager.MonsterKind>();

        [Test]
        public void PhaseTotals_MatchTheBalanceTable()
        {
            Assert.That(SpawnQuota.PhaseTotal(0), Is.EqualTo(37));
            Assert.That(SpawnQuota.PhaseTotal(1), Is.EqualTo(50));
            Assert.That(SpawnQuota.PhaseTotal(2), Is.EqualTo(60));
            Assert.That(SpawnQuota.PhaseTotal(3), Is.EqualTo(97));
            Assert.That(SpawnQuota.PhaseTotal(4), Is.EqualTo(130));
            Assert.That(SpawnQuota.RunTotal, Is.EqualTo(374));
        }

        [Test]
        public void PhaseIndex_FollowsTheClock()
        {
            Assert.That(SpawnQuota.PhaseIndex(0f), Is.EqualTo(0));
            Assert.That(SpawnQuota.PhaseIndex(239.9f), Is.EqualTo(0));
            Assert.That(SpawnQuota.PhaseIndex(240f), Is.EqualTo(1));
            Assert.That(SpawnQuota.PhaseIndex(599f), Is.EqualTo(3));
            Assert.That(SpawnQuota.PhaseIndex(600f), Is.EqualTo(4));
            Assert.That(SpawnQuota.PhaseIndex(9000f), Is.EqualTo(4));
        }

        [Test]
        public void Plan_KeepsThePhaseTotal_AndTheFortySixtySplit()
        {
            SpawnQuota.BuildPlan(1, 0f, 0f, _plan);

            Assert.That(_plan.Count, Is.EqualTo(50));
            Assert.That(Count(EnumManager.MonsterKind.Stacker), Is.EqualTo(25));
            Assert.That(Count(EnumManager.MonsterKind.Deasor), Is.EqualTo(25));
            Assert.That(Count(EnumManager.MonsterKind.Waltroy), Is.Zero, "no Waltroy before minute six");
        }

        [Test]
        public void Plan_FirstPhaseIsStackersOnly_EvenForATurtle()
        {
            SpawnQuota.BuildPlan(0, 1f, 1f, _plan);

            Assert.That(_plan.Count, Is.EqualTo(37));
            Assert.That(Count(EnumManager.MonsterKind.Stacker), Is.EqualTo(37));
        }

        [Test]
        public void Plan_TurtlePullsMoreWaltroys_GuardPlayPullsMoreDeasors()
        {
            SpawnQuota.BuildPlan(2, 0f, 0f, _plan);
            int baseWaltroy = Count(EnumManager.MonsterKind.Waltroy);
            int baseDeasor = Count(EnumManager.MonsterKind.Deasor);

            SpawnQuota.BuildPlan(2, 1f, 0f, _plan);
            Assert.That(Count(EnumManager.MonsterKind.Waltroy), Is.GreaterThan(baseWaltroy));

            SpawnQuota.BuildPlan(2, 0f, 1f, _plan);
            Assert.That(Count(EnumManager.MonsterKind.Deasor), Is.GreaterThan(baseDeasor));
            Assert.That(_plan.Count, Is.EqualTo(60), "the habit bends the mix, never the total");
        }

        [Test]
        public void Plan_InterleavesTheRoles()
        {
            SpawnQuota.BuildPlan(4, 0f, 0f, _plan);

            Assert.That(_plan.Count, Is.EqualTo(130));

            bool mixed = _plan[0] != _plan[1] || _plan[0] != _plan[2] || _plan[0] != _plan[3];
            Assert.That(mixed, Is.True, "a phase must not open with four of the same role");
        }

        [Test]
        public void QuotaSpawner_ReleasesThePhaseEvenly_AndStopsAtTheRunTotal()
        {
            GameFlowModel model = new GameFlowModel();
            model.Reset();
            model.SetQuotaSpawner(true);

            Assert.That(model.Advance(120f), Is.EqualTo(18), "half of the first phase's 37");

            // Phase 0's half was handed out above; the clock is not reset, so total across the run.
            int total = 18;
            for (int i = 0; i < 720; i++)
            {
                int due = model.Advance(1f);
                total += due;
                for (int d = 0; d < due; d++)
                {
                    Assert.That(model.TryTakeSpawn(out _), Is.True);
                }
            }

            Assert.That(total, Is.EqualTo(SpawnQuota.RunTotal));
        }

        [Test]
        public void QuotaSpawner_SpreadsTheBossPhaseOverTwoMinutes()
        {
            GameFlowModel model = new GameFlowModel();
            model.Reset();
            model.SetQuotaSpawner(true);

            model.Advance(600f);
            int duringFirstMinute = model.Advance(60f);

            Assert.That(duringFirstMinute, Is.EqualTo(65f).Within(1f), "130 over two minutes, not a wall");
        }

        [Test]
        public void DeferredSpawns_ComeBackBeforeNewOnes()
        {
            GameFlowModel model = new GameFlowModel();
            model.Reset();
            model.SetQuotaSpawner(true);
            model.Advance(600f);
            model.Advance(30f);

            Assert.That(model.TryTakeSpawn(out _), Is.True);
            model.RequeueSpawn(EnumManager.MonsterKind.Waltroy);

            Assert.That(model.TryTakeSpawn(out EnumManager.MonsterKind next), Is.True);
            Assert.That(next, Is.EqualTo(EnumManager.MonsterKind.Waltroy), "the held spawn is not lost");
        }

        [Test]
        public void DeferredSpawns_DoNotBlockTheRolesThatCanWalkIn()
        {
            GameFlowModel model = new GameFlowModel();
            model.Reset();
            model.SetQuotaSpawner(true);

            // Two siege spawns are holding out for a structure that does not exist yet.
            model.RequeueSpawn(EnumManager.MonsterKind.Waltroy);
            model.RequeueSpawn(EnumManager.MonsterKind.Waltroy);
            model.Advance(600f);
            model.Advance(60f);

            Assert.That(model.TryTakeSpawn(k => k != EnumManager.MonsterKind.Waltroy,
                out EnumManager.MonsterKind kind), Is.True, "a walk-in role must still come through");
            Assert.That(kind, Is.Not.EqualTo(EnumManager.MonsterKind.Waltroy));

            Assert.That(model.TryTakeSpawn(_ => true, out EnumManager.MonsterKind held), Is.True);
            Assert.That(held, Is.EqualTo(EnumManager.MonsterKind.Waltroy), "the held spawns stay queued");
        }

        private int Count(EnumManager.MonsterKind kind)
        {
            int count = 0;
            for (int i = 0; i < _plan.Count; i++)
            {
                if (_plan[i] == kind)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
