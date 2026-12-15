using Agate.MVC.Base;
using ProjectTA.Message;
using ProjectTA.Module.Build;
using ProjectTA.Module.GameConstants;
using ProjectTA.Module.Territory;
using UnityEngine;

namespace ProjectTA.Module.GameFlow
{
    /// <summary>
    /// Drives the run: ticks the clock, spawns monsters on the reference cadence, and keeps the tally.
    /// It never calls into the monster pool directly — spawns go out as a message.
    ///
    /// The ring the monsters appear outside is tracked from wall-built messages rather than read off
    /// the territory controller, so the two modules stay independent.
    /// </summary>
    public class GameFlowController : ObjectController<GameFlowController, GameFlowModel, GameFlowView>
    {
        private bool[] _ringHasWall = System.Array.Empty<bool>();

        /// <summary>Ring geometry, so the spawner measures the same rectangle the walls are built on.</summary>
        private TerritoryLayout _layout = new TerritoryLayout(new TerritoryConstants());

        private int _outermostWallIndex = -1;

        /// <summary>Spawn distances are game data, not code: read once from the GameConstants asset.</summary>
        private MonsterConstants _monsterConstants = new MonsterConstants();

        /// <summary>Pause and slow motion are run-local: both are just a time scale, no new run state.</summary>
        private bool _isPaused;
        private bool _isSlowMotion;

        /// <summary>Kill freeze: its own unscaled countdown, applied on top of pause and slow motion.</summary>
        private readonly HitStopModel _hitStop = new HitStopModel();

        /// <summary>Accessibility: the saved setting that turns the kill freeze off.</summary>
        private bool _reduceMotion;

        /// <summary>-1 so the very first tick publishes 0:00; the HUD never has to guess.</summary>
        private int _lastClockSecond = -1;
        private bool _noSpawn;
        private bool _fastForward;

        /// <summary>Quota rule: Deasor waits for a guard, Waltroy for a structure. Stacker never waits.</summary>
        private bool _hasGuard;
        private bool _hasStructure;

        public void InitModel(IGameConstantsModel gameConstants)
        {
            if (gameConstants == null || gameConstants.GameConstants == null)
            {
                Debug.LogError("GAMECONSTANTS IS NULL");
                return;
            }

            _layout = new TerritoryLayout(gameConstants.GameConstants.TerritoryConstants);
            _ringHasWall = new bool[_layout.RingCount];

            if (gameConstants.GameConstants.MonsterConstants != null)
            {
                _monsterConstants = gameConstants.GameConstants.MonsterConstants;
            }

            _model.SetQuotaSpawner(_monsterConstants.QuotaSpawn);
        }

        public override void SetView(GameFlowView view)
        {
            base.SetView(view);
            _model.Reset();
            view.SetCallback(OnTick);
            view.SetPauseCallback(OnPausePressed);
            view.SetTimeScale(1f);
            view.SetSpawnDistance(_monsterConstants.CameraSpawnDistance);
            _isPaused = false;
            _isSlowMotion = false;
            _hitStop.Clear();
            _lastClockSecond = -1;
        }

        /// <summary>Escape toggles pause. Time scale 0 freezes FixedUpdate, so nothing else needs a flag.</summary>
        private void OnPausePressed()
        {
            if (_model.IsDefeat || _model.IsVictory)
            {
                return;
            }

            // GDD §15: ESC closes the statue panel rather than pausing the run underneath it.
            if (_isSlowMotion)
            {
                Publish(new RequestToggleSkillUpgradePanelMessage());
                return;
            }

            _isPaused = !_isPaused;
            ApplyTimeScale();
            Publish(new PauseToggledMessage(_isPaused));
        }

        /// <summary>The skill upgrade interface asks for slow motion; pause wins when both are on.</summary>
        public void OnSkillUpgradePanelToggled(SkillUpgradePanelToggledMessage message)
        {
            if (_model.IsDefeat || _model.IsVictory)
            {
                return;
            }

            _isSlowMotion = message.IsOpen;
            ApplyTimeScale();
        }

        /// <summary>
        /// The freeze counts on unscaled seconds and clears itself. Update still runs at time scale 0.05,
        /// so the countdown ticks even while the frame is stopped, and the scale is restored once.
        /// </summary>
        private void TickHitStop()
        {
            if (_hitStop.Tick(Time.unscaledDeltaTime))
            {
                ApplyTimeScale();
            }
        }

        /// <summary>
        /// One time scale for the whole run, most severe first: a paused run stays paused, a kill freeze
        /// outranks the statue panel's slow motion, and the freeze restores whatever was underneath it.
        /// </summary>
        private void ApplyTimeScale()
        {
            if (_view == null)
            {
                return;
            }

            if (_isPaused)
            {
                _view.SetTimeScale(0f);
                return;
            }

            if (_hitStop.IsActive)
            {
                _view.SetTimeScale(_view.HitStopScale);
                return;
            }

            _view.SetTimeScale(_isSlowMotion ? _view.SlowMotionScale : 1f);
        }

        private void OnTick(float deltaSeconds)
        {
            TickHitStop();

            int due = _model.Advance(deltaSeconds * (_fastForward ? 2f : 1f));

            if (_model.UseQuotaSpawner)
            {
                for (int i = 0; i < due; i++)
                {
                    SpawnFromQuota();
                }

                // One slot a frame drains whatever was deferred, the moment its target unlocks.
                SpawnFromQuota();
            }
            else
            {
                for (int i = 0; i < due && !_noSpawn; i++)
                {
                    SpawnMonster();
                }
            }

            int wholeSecond = Mathf.FloorToInt(_model.GameSeconds);
            if (wholeSecond != _lastClockSecond)
            {
                _lastClockSecond = wholeSecond;
                Publish(new RunClockMessage(wholeSecond));
            }

            // The ten-minute boss fires once; the boss module (4.2/4.3) consumes the message.
            if (_model.TryTriggerBoss())
            {
                Publish(new BossSpawnedMessage());
            }
        }

        // Player death is no longer a GameOver (GDD §4: -30 statue HP + respawn). The statue's
        // death is the only defeat path, and it arrives as GameStateMessage(GameOver) from Statue.

        public void OnCheatToggled(CheatToggledMessage message)
        {
            switch (message.Cheat)
            {
                case Utility.EnumManager.CheatType.NoSpawn:
                    _noSpawn = message.Enabled;
                    break;
                case Utility.EnumManager.CheatType.FastForward:
                    _fastForward = message.Enabled;
                    break;
            }
        }

        public void OnBossDefeated(BossDefeatedMessage message)
        {
            if (_model.MarkVictory())
            {
                _view?.SetTimeScale(0f);
                Publish(new GameStateMessage(Utility.EnumManager.GameState.GameWin));
            }
        }

        /// <summary>Quota mode: the plan names the role; an unavailable target holds the spawn back.</summary>
        private void SpawnFromQuota()
        {
            if (_noSpawn)
            {
                return;
            }

            // At most one pass over the three roles, so a fully deferred queue cannot spin here.
            for (int attempt = 0; attempt < 4; attempt++)
            {
                if (!_model.TryTakeSpawn(IsRoleOnField, out Utility.EnumManager.MonsterKind kind))
                {
                    return;
                }

                if (!IsRoleOnField(kind))
                {
                    // A due spawn whose role is still missing waits for its target instead of being lost.
                    _model.RequeueSpawn(kind);
                    continue;
                }

                SpawnMonster(kind);
                return;
            }
        }

        private bool IsRoleOnField(Utility.EnumManager.MonsterKind kind)
        {
            switch (kind)
            {
                case Utility.EnumManager.MonsterKind.Deasor:
                    return _hasGuard;
                case Utility.EnumManager.MonsterKind.Waltroy:
                    return _hasStructure;
                default:
                    return true;
            }
        }

        private void SpawnMonster()
        {
            // ASA names the role for the current window; a Balanced verdict leaves the FSA phase mix in charge.
            Utility.EnumManager.MonsterKind kind = _model.Profile == AdaptiveAi.AdaptiveProfile.Balanced
                ? BuildRules.PickMonsterKind(
                    _model.GameSeconds, UnityEngine.Random.value, _model.TurtleScore, _model.GuardScore)
                : BuildRules.PickMonsterKind(_model.Profile);
            SpawnMonster(kind);
        }

        private void SpawnMonster(Utility.EnumManager.MonsterKind kind)
        {
            Vector2 statue = _view.StatuePosition;
            int side = Random.Range(0, 4);
            Vector2 position;

            if (_outermostWallIndex >= 0)
            {
                Vector2 ring = _layout.GetRingSize(_outermostWallIndex);
                position = GameFlowModel.GetRingSpawnPosition(
                    side, statue, ring.x, ring.y, Random.value, _monsterConstants.SpawnOffset);
            }
            else
            {
                _view.GetHalfViewSize(out float halfWidth, out float halfHeight);
                Camera camera = _view.Camera;
                Vector2 cameraPosition = camera != null ? (Vector2)camera.transform.position : statue;
                position = GameFlowModel.GetCameraSpawnPosition(
                    side, cameraPosition, halfWidth, halfHeight, Random.value, _monsterConstants.CameraSpawnDistance);
            }

            // Reference spawns always land outside the statue heal radius, so the tougher, richer
            // variant never appears from this path. The flag stays in the message for the boss pass.
            Publish(new RequestSpawnMonsterMessage(position, false, kind));

            // GDD §7: the monster appears off screen, so the border marker is the only warning.
            _view?.ShowSpawnWarning(position);
        }

        public void OnThreatLevel(ThreatLevelMessage message)
        {
            _model.SetAdaptiveScores(message.TurtleScore, message.GuardScore);
            _model.SetAdaptiveProfile(message.Profile, message.SpawnRateMultiplier);
        }

        public void OnWallSegmentBuilt(WallSegmentBuiltMessage message)
        {
            _hasStructure = true;

            if (message.TerritoryIndex < 0 || message.TerritoryIndex >= _ringHasWall.Length)
            {
                return;
            }

            _ringHasWall[message.TerritoryIndex] = true;
            RecomputeOutermostWall();
        }

        public void OnTowerBuilt(TowerBuiltMessage message)
        {
            _hasStructure = true;

            if (message.TerritoryIndex < 0 || message.TerritoryIndex >= _ringHasWall.Length)
            {
                return;
            }

            _ringHasWall[message.TerritoryIndex] = true;
            RecomputeOutermostWall();
        }

        /// <summary>Quota rule: the first guard on the field unlocks the deferred Deasors.</summary>
        public void OnGuardBuilt(GuardBuiltMessage message)
        {
            _hasGuard = true;
        }

        private void RecomputeOutermostWall()
        {
            for (int i = _ringHasWall.Length - 1; i >= 0; i--)
            {
                if (_ringHasWall[i])
                {
                    _outermostWallIndex = i;
                    return;
                }
            }

            _outermostWallIndex = -1;
        }

        public void OnMonsterKilled(MonsterKilledMessage message)
        {
            _model.RegisterMonsterKilled(message.EssenceValue);

            // Kill freeze. Skipped while paused or in the statue panel: a menu that stutters on a tower
            // kill reads as a frame drop, not as feedback.
            if (_view != null && !_isPaused && !_isSlowMotion && !_reduceMotion)
            {
                _hitStop.Request(_view.KillHitStopSeconds);
                ApplyTimeScale();
            }
        }

        /// <summary>GDD §15 accessibility: the saved toggle. A freeze is the first thing to go.</summary>
        public void OnToggleReduceMotion(ToggleReduceMotionMessage message)
        {
            _reduceMotion = message.ReduceMotion;

            if (!_reduceMotion)
            {
                return;
            }

            _hitStop.Clear();
            ApplyTimeScale();
        }

        /// <summary>
        /// Statue health drives the screen grade, so the vignette answers "how bad is it?" even when the
        /// player is on the far side of the map. Every hit also throws a red pulse.
        /// </summary>
        public void OnStatueDamaged(StatueDamagedMessage message)
        {
            if (_view == null)
            {
                return;
            }

            _view.SetStatueThreat(message.HealthFraction);
            _view.PulseDamage();
        }

        public void OnTreeChopped(TreeChoppedMessage message)
        {
            _model.RegisterTreeChopped();
        }

        /// <summary>
        /// Playing means "a new run starts", so the reset lives here. GameOver marks the defeat flag so
        /// the spawn clock stops for good, and freezes the world — nothing reads a GameState.Pause,
        /// pause is a time scale on this side only.
        /// </summary>
        public void OnGameState(GameStateMessage message)
        {
            if (message.GameState == Utility.EnumManager.GameState.GameOver)
            {
                _model.MarkDefeat();
                _isPaused = false;
                _isSlowMotion = false;

                if (_view != null)
                {
                    _view.SetTimeScale(0f);
                }

                return;
            }

            if (message.GameState == Utility.EnumManager.GameState.GameWin)
            {
                _model.MarkVictory();
                _isPaused = false;
                _isSlowMotion = false;

                if (_view != null)
                {
                    _view.SetTimeScale(0f);
                }

                return;
            }

            if (message.GameState != Utility.EnumManager.GameState.Playing)
            {
                return;
            }

            _model.Reset();
            for (int i = 0; i < _ringHasWall.Length; i++)
            {
                _ringHasWall[i] = false;
            }

            _outermostWallIndex = -1;
            _hasGuard = false;
            _hasStructure = false;
            _isPaused = false;
            _isSlowMotion = false;
            _hitStop.Clear();
            _lastClockSecond = -1;

            if (_view != null)
            {
                _view.SetTimeScale(1f);
                _view.ResetScreenEffects();
            }
        }
    }
}
