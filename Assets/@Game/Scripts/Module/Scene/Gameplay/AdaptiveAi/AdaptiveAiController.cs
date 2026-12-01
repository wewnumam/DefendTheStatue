using System.Collections.Generic;
using Agate.MVC.Base;
using ProjectTA.Message;
using ProjectTA.Module.GameConstants;
using ProjectTA.Module.Territory;
using ProjectTA.Utility;
using UnityEngine;

namespace ProjectTA.Module.AdaptiveAi
{
    /// <summary>
    /// View-less: it reads the bus and publishes one threat dial. Ticks on the run clock (once a second),
    /// which is plenty for a difficulty knob, and mirrors monster positions so it can tell whether the
    /// statue is being leaned on.
    /// </summary>
    public class AdaptiveAiController : BaseController<AdaptiveAiController>
    {
        /// <summary>Statue heal radius (GDD §5); anything inside counts as pressure on the statue.</summary>
        private const float StatuePressureRadius = 120f;

        private readonly AdaptiveAiModel _model = new AdaptiveAiModel();
        private readonly Dictionary<int, Vector2> _monsterPositions = new Dictionary<int, Vector2>();

        /// <summary>Ring 0 geometry: "inside the walls" is a rectangle, and only the GDD asset knows it.</summary>
        private Territory.TerritoryLayout _layout = new Territory.TerritoryLayout(new GameConstants.TerritoryConstants());

        private Transform _player;
        private float _statueHealthFraction = 1f;
        private float _playerHealthFraction = 1f;

        public AdaptiveAiModel Model => _model;

        public void InitModel(IGameConstantsModel gameConstants)
        {
            if (gameConstants?.GameConstants?.TerritoryConstants == null)
            {
                return;
            }

            _layout = new Territory.TerritoryLayout(gameConstants.GameConstants.TerritoryConstants);
        }

        public void SetPlayerTransform(Transform player)
        {
            _player = player;
        }

        public void OnRunClock(RunClockMessage message)
        {
            if (_player == null)
            {
                return;
            }

            _model.Tick(
                1f,
                IsPlayerNearStatue(),
                CountMonstersNearStatue(),
                _statueHealthFraction,
                _playerHealthFraction,
                IsPlayerInsideTerritory());

            float buff = _model.MonsterBuff;
            Publish(new ThreatLevelMessage(
                _model.Threat,
                buff,
                _model.TurtleScore,
                _model.GuardScore,
                _model.Profile,
                _model.SpawnRateMultiplier));
        }

        public void OnPlayerStatsChanged(PlayerStatsChangedMessage message)
        {
            _playerHealthFraction = message.MaxHealth <= 0f ? 1f : message.Health / message.MaxHealth;
        }

        public void OnStatueDamaged(StatueDamagedMessage message)
        {
            _statueHealthFraction = message.MaxHealth <= 0f ? 1f : message.Health / message.MaxHealth;
        }

        public void OnMonsterKilled(MonsterKilledMessage message)
        {
            _monsterPositions.Remove(message.MonsterId);

            if (message.Source == DamageSource.Guard)
            {
                _model.RegisterGuardKill();
            }
            else if (message.Source == DamageSource.Player || message.Source == DamageSource.Trap)
            {
                _model.RegisterPlayerKill();
            }
            else if (message.Source == DamageSource.Tower || message.Source == DamageSource.Ally)
            {
                _model.RegisterOtherKill();
            }
        }

        public void OnMonsterSpawned(MonsterSpawnedMessage message)
        {
            _monsterPositions[message.MonsterId] = message.Position;
        }

        public void OnGuardFired(GuardFiredMessage message)
        {
            _model.RegisterGuardShot();
        }

        public void OnGameState(GameStateMessage message)
        {
            if (message.GameState != EnumManager.GameState.Playing)
            {
                return;
            }

            _model.Reset();
            _monsterPositions.Clear();
            _statueHealthFraction = 1f;
            _playerHealthFraction = 1f;
        }

        private bool IsPlayerNearStatue()
        {
            return ((Vector2)_player.position).sqrMagnitude <= StatuePressureRadius * StatuePressureRadius;
        }

        /// <summary>
        /// ASA's "camping behind the walls" signal: inside ring 0's rectangle. The statue radius is a
        /// separate profile, so the two are reported independently and the window decides between them.
        /// </summary>
        private bool IsPlayerInsideTerritory()
        {
            Vector2 size = _layout.GetRingSize(0);
            Vector2 position = _player.position;
            return Mathf.Abs(position.x) <= size.x * 0.5f && Mathf.Abs(position.y) <= size.y * 0.5f;
        }

        private int CountMonstersNearStatue()
        {
            int count = 0;
            float sqrRadius = StatuePressureRadius * StatuePressureRadius;

            foreach (KeyValuePair<int, Vector2> monster in _monsterPositions)
            {
                if (monster.Value.sqrMagnitude <= sqrRadius)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
