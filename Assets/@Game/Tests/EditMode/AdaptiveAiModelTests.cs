using NUnit.Framework;
using ProjectTA.Module.AdaptiveAi;

namespace ProjectTA.Tests.EditMode
{
    /// <summary>
    /// GDD §14: three scores make a threat level, the safety net halves it, and the spawn buff never
    /// passes 1.5x.
    /// </summary>
    public class AdaptiveAiModelTests
    {
        private AdaptiveAiModel _model;

        [SetUp]
        public void SetUp()
        {
            _model = new AdaptiveAiModel();
            _model.Reset();
        }

        [Test]
        public void CampingTheStatue_RaisesTheTurtleScoreOverTime()
        {
            _model.Tick(1f, true, 0, 1f, 1f);
            float first = _model.TurtleScore;
            Assert.That(first, Is.GreaterThan(0f));

            for (int i = 0; i < 20; i++)
            {
                _model.Tick(1f, true, 0, 1f, 1f);
            }

            Assert.That(_model.TurtleScore, Is.GreaterThan(first));
            Assert.That(_model.TurtleScore, Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void FightingAwayFromTheStatue_KeepsTheTurtleScoreDown()
        {
            for (int i = 0; i < 20; i++)
            {
                _model.Tick(1f, false, 0, 1f, 1f);
            }

            Assert.That(_model.TurtleScore, Is.EqualTo(0f));
        }

        [Test]
        public void GuardScore_IsTheGuardShareOfTheWork()
        {
            _model.RegisterGuardShot();
            _model.RegisterGuardShot();
            _model.RegisterGuardShot();
            _model.RegisterPlayerKill();

            _model.Tick(1f, false, 0, 1f, 1f);

            Assert.That(_model.GuardScore, Is.EqualTo(0.75f).Within(0.001f));
        }

        [Test]
        public void Neglect_GrowsAsTheStatueWeakensAndMonstersPress()
        {
            _model.Tick(1f, false, 0, 1f, 1f);
            Assert.That(_model.NeglectScore, Is.EqualTo(0f));

            _model.Tick(1f, false, 1, 0.4f, 1f);
            Assert.That(_model.NeglectScore, Is.GreaterThan(0.4f));
        }

        [Test]
        public void SafetyNet_HalvesTheThreatWhenSomeoneIsNearlyDead()
        {
            for (int i = 0; i < 30; i++)
            {
                _model.Tick(1f, true, 0, 1f, 1f);
            }

            float healthyThreat = _model.Threat;
            Assert.That(healthyThreat, Is.GreaterThan(0f));

            _model.Tick(1f, true, 0, 0.2f, 1f);
            Assert.That(_model.Threat, Is.LessThan(healthyThreat));
        }

        [Test]
        public void GuardKills_ReplaceTheShotProxy()
        {
            _model.RegisterGuardShot();
            _model.RegisterGuardShot();
            _model.RegisterGuardShot();
            _model.RegisterPlayerKill();
            _model.Tick(0.1f, false, 0, 1f, 1f);
            Assert.That(_model.GuardScore, Is.EqualTo(0.75f).Within(0.001f), "shot proxy before a guard kill");

            _model.RegisterGuardKill();
            _model.RegisterPlayerKill();
            _model.Tick(0.1f, false, 0, 1f, 1f);
            Assert.That(_model.GuardScore, Is.EqualTo(1f / 3f).Within(0.001f),
                "GDD §14: guard kills / total kills once a guard kill exists");
        }

        [Test]
        public void MonsterBuff_StaysInsideTheGddCap()
        {
            Assert.That(_model.MonsterBuff, Is.EqualTo(1f).Within(0.001f));

            for (int i = 0; i < 40; i++)
            {
                _model.Tick(1f, true, 0, 0.01f, 0.01f);
            }

            Assert.That(_model.MonsterBuff, Is.LessThanOrEqualTo(AdaptiveAiModel.MaxMonsterBuff));
        }

        /// <summary>Runs one full ASA window: thirty one-second samples of the same habit.</summary>
        private void RunWindow(bool atStatue, bool insideTerritory)
        {
            int ticks = (int)AdaptiveAiModel.ProfileWindowSeconds;
            for (int i = 0; i < ticks; i++)
            {
                _model.Tick(1f, atStatue, 0, 1f, 1f, insideTerritory);
            }
        }

        [Test]
        public void CampingTheStatue_AsksForASiegeWave()
        {
            RunWindow(atStatue: true, insideTerritory: true);

            Assert.That(_model.Profile, Is.EqualTo(AdaptiveProfile.StatueCamp));
            Assert.That(
                ProjectTA.Module.Build.BuildRules.PickMonsterKind(_model.Profile),
                Is.EqualTo(Utility.EnumManager.MonsterKind.Waltroy),
                "GDD §14: turtle play pulls more Waltroys");
        }

        [Test]
        public void CampingBehindTheWalls_AsksForWaltroys()
        {
            RunWindow(atStatue: false, insideTerritory: true);

            Assert.That(_model.Profile, Is.EqualTo(AdaptiveProfile.WallCamp));
            Assert.That(
                ProjectTA.Module.Build.BuildRules.PickMonsterKind(_model.Profile),
                Is.EqualTo(Utility.EnumManager.MonsterKind.Waltroy));
        }

        [Test]
        public void FightingOutInTheOpen_LeavesTheFsaMixAlone()
        {
            RunWindow(atStatue: false, insideTerritory: false);

            Assert.That(_model.Profile, Is.EqualTo(AdaptiveProfile.Balanced),
                "no habit means the GDD phase table keeps the mix");
        }

        [Test]
        public void GuardKills_OutrankCamping_AndAskForDeasors()
        {
            _model.RegisterGuardKill();
            _model.RegisterGuardKill();
            _model.RegisterPlayerKill();

            RunWindow(atStatue: true, insideTerritory: true);

            Assert.That(_model.Profile, Is.EqualTo(AdaptiveProfile.GuardReliant));
            Assert.That(
                ProjectTA.Module.Build.BuildRules.PickMonsterKind(_model.Profile),
                Is.EqualTo(Utility.EnumManager.MonsterKind.Deasor));
        }

        [Test]
        public void Profile_HoldsUntilTheNextWindowEnds()
        {
            RunWindow(atStatue: true, insideTerritory: true);
            Assert.That(_model.Profile, Is.EqualTo(AdaptiveProfile.StatueCamp));

            // Ten seconds of the next window is not yet a verdict.
            for (int i = 0; i < 10; i++)
            {
                _model.Tick(1f, false, 0, 1f, 1f, false);
            }

            Assert.That(_model.Profile, Is.EqualTo(AdaptiveProfile.StatueCamp));
        }

        [Test]
        public void AStrugglingRun_GetsFewerSpawns()
        {
            _model.Tick(1f, false, 0, 1f, 1f);
            Assert.That(_model.SpawnRateMultiplier, Is.EqualTo(1f).Within(0.001f));

            _model.Tick(1f, false, 0, 0f, 0f);

            Assert.That(
                _model.SpawnRateMultiplier,
                Is.EqualTo(AdaptiveAiModel.StrugglingSpawnRate).Within(0.001f),
                "statue and player nearly dead: the spawn clock must slow down, not speed up");
        }
    }
}
