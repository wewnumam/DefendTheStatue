using NUnit.Framework;
using ProjectTA.Module.Build;
using ProjectTA.Module.GameConstants;
using ProjectTA.Module.GameFlow;
using ProjectTA.Module.Guard;
using ProjectTA.Module.Monster;
using ProjectTA.Module.Territory;
using ProjectTA.Module.Tower;
using UnityEngine;

namespace ProjectTA.Tests.EditMode
{
    /// <summary>
    /// GDD §7/§9 structure damage and §14 adaptive spawn weighting. Plain models only, so the
    /// headless harness runs them without the Unity scene.
    /// </summary>
    public class StructureAndAdaptiveTests
    {
        [Test]
        public void Tower_TakesFortyDamageThenBreaks()
        {
            var tower = new TowerState(Vector2.zero, 0, 0, new TowerConstants());
            Assert.That(tower.MaxHealth, Is.EqualTo(40f), "GDD §9 tower HP 40");

            Assert.That(tower.ApplyDamage(30f), Is.False);
            Assert.That(tower.Health, Is.EqualTo(10f));

            Assert.That(tower.ApplyDamage(10f), Is.True);
            Assert.That(tower.IsDestroyed, Is.True);
        }

        [Test]
        public void Wall_TakesHundredDamageAndRebuildStartsFull()
        {
            var territory = new TerritoryState(0, "Wilayah 1", 100f, 100f, true, 100f);
            territory.MarkWallSegmentBuilt(0);
            Assert.That(territory.WallHealth[0], Is.EqualTo(100f), "GDD §9 wall HP 100");

            Assert.That(territory.ApplyWallDamage(0, 99f), Is.False);
            Assert.That(territory.WallHealth[0], Is.EqualTo(1f));

            Assert.That(territory.ApplyWallDamage(0, 1f), Is.True);
            Assert.That(territory.WallSegmentsBuilt[0], Is.False, "a broken wall frees its slot");

            territory.MarkWallSegmentBuilt(0);
            Assert.That(territory.WallHealth[0], Is.EqualTo(100f), "a rebuilt wall starts full");
        }

        [Test]
        public void Monster_BitesAStructureOncePerInterval()
        {
            var monster = new MonsterState(0, Vector2.zero, false, new MonsterConstants());
            Assert.That(monster.TryAttackStructure(1f), Is.True);
            Assert.That(monster.TryAttackStructure(1f), Is.False, "bite clock is shared");

            monster.TickAttackCooldown(monster.AttackIntervalSeconds + 0.01f);
            Assert.That(monster.TryAttackStructure(1f), Is.True);
        }

        [Test]
        public void Monster_RetreatingOrControlledCannotBiteStructures()
        {
            var retreating = new MonsterState(0, Vector2.zero, false, new MonsterConstants());
            retreating.IsRetreating = true;
            Assert.That(retreating.TryAttackStructure(1f), Is.False);

            var controlled = new MonsterState(1, Vector2.zero, false, new MonsterConstants());
            controlled.ApplyMindControl(1f, 1.5f);
            Assert.That(controlled.TryAttackStructure(1f), Is.False);
        }

        [Test]
        public void TurtleScore_SpeedsTheSpawnClock()
        {
            var flow = new GameFlowModel();
            float baseline = flow.CurrentSpawnIntervalSeconds;

            flow.SetAdaptiveScores(1f, 0f);
            Assert.That(flow.CurrentSpawnIntervalSeconds, Is.LessThan(baseline),
                "GDD §14: camping makes spawns faster");
            Assert.That(flow.CurrentSpawnIntervalSeconds, Is.EqualTo(baseline * 0.6f).Within(0.001f));
        }

        [Test]
        public void TurtleScore_AddsWaltroysEvenInTheFirstPhase()
        {
            Assert.That(
                BuildRules.PickMonsterKind(60f, 0.9f, 1f, 0f),
                Is.EqualTo(ProjectTA.Utility.EnumManager.MonsterKind.Waltroy));
        }

        [Test]
        public void GuardScore_AddsDeasorsInTheLatePhase()
        {
            Assert.That(
                BuildRules.PickMonsterKind(600f, 0.9f, 0f, 1f),
                Is.EqualTo(ProjectTA.Utility.EnumManager.MonsterKind.Deasor));
        }

        [Test]
        public void AdaptiveScores_ResetWithTheRun()
        {
            var flow = new GameFlowModel();
            flow.SetAdaptiveScores(1f, 1f);
            flow.SetAdaptiveProfile(ProjectTA.Module.AdaptiveAi.AdaptiveProfile.GuardReliant, 0.6f);
            flow.Reset();

            Assert.That(flow.TurtleScore, Is.EqualTo(0f));
            Assert.That(flow.GuardScore, Is.EqualTo(0f));
            Assert.That(flow.Profile, Is.EqualTo(ProjectTA.Module.AdaptiveAi.AdaptiveProfile.Balanced));
            Assert.That(flow.SpawnRateMultiplier, Is.EqualTo(1f));
        }

        [Test]
        public void PerimeterFoundationsStandOutsideTheSecondTerritory()
        {
            var layout = new GuardLayout(new TerritoryConstants());
            Vector2 position = layout.GetFoundationPosition(10, 0, 4);

            Assert.That(layout.GetRingIndex(10), Is.EqualTo(2));
            Assert.That(layout.IsInsideRing(position, 1), Is.False,
                "GDD §6: perimeter guards patrol outside territory 2");
        }

        [Test]
        public void BossSize_ComesFromTheGddEighty()
        {
            Assert.That(new BossConstants().Size, Is.EqualTo(80f), "GDD §8 boss size 80");
        }

        [Test]
        public void StatueCampProfile_SpawnsWaltroys()
        {
            Assert.That(
                BuildRules.PickMonsterKind(ProjectTA.Module.AdaptiveAi.AdaptiveProfile.StatueCamp),
                Is.EqualTo(ProjectTA.Utility.EnumManager.MonsterKind.Waltroy),
                "GDD §14 turtle play adds siege monsters");
        }
    }
}
