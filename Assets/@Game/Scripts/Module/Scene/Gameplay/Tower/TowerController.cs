using System.Collections.Generic;
using Agate.MVC.Base;
using ProjectTA.Message;
using ProjectTA.Module.GameConstants;
using ProjectTA.Utility;
using UnityEngine;

namespace ProjectTA.Module.Tower
{
    /// <summary>
    /// Owns every built tower and fires them on the reference cadence. Monster positions are
    /// mirrored from spawn and kill messages, so towers never read the monster model directly.
    /// </summary>
    public class TowerController : ObjectController<TowerController, TowerModel, TowerView>
    {
        private readonly Dictionary<int, Vector2> _monsterPositions = new Dictionary<int, Vector2>();
        private readonly List<int> _targets = new List<int>();

        public void InitModel(IGameConstantsModel gameConstants)
        {
            if (gameConstants == null || gameConstants.GameConstants == null)
            {
                Debug.LogError("GAMECONSTANTS IS NULL");
                return;
            }

            _model.SetTowerConstants(gameConstants.GameConstants.TowerConstants);
        }

        public override void SetView(TowerView view)
        {
            base.SetView(view);
            _model.Clear();
            _monsterPositions.Clear();
            view.SetCallback(OnTick);
        }

        public void OnTowerBuilt(TowerBuiltMessage message)
        {
            _model.Add(message.Position, message.TerritoryIndex, message.CornerIndex);
            _view.AddTower(
                message.TerritoryIndex,
                message.CornerIndex,
                message.Position,
                _model.Constants.Size,
                _model.Constants.AttackRange);
        }

        /// <summary>
        /// GDD §9: a monster chewed a tower. Health lives in the model; the view is torn down only on
        /// the hit that kills it, and BuildController frees the slot from TowerDestroyedMessage.
        /// </summary>
        public void OnRequestTowerDamage(RequestTowerDamageMessage message)
        {
            int index = _model.FindIndex(message.TerritoryIndex, message.CornerIndex);
            if (index < 0)
            {
                return;
            }

            TowerState tower = _model.Get(index);
            Vector2 position = tower.Position;
            bool destroyed = _model.Damage(index, message.Amount, out tower);
            if (tower == null)
            {
                return;
            }

            Publish(new TowerDamagedMessage(
                message.TerritoryIndex, message.CornerIndex, position, tower.Health, tower.MaxHealth));

            if (!destroyed)
            {
                return;
            }

            _view.RemoveTower(message.TerritoryIndex, message.CornerIndex);
            _model.RemoveAt(index);
            Publish(new TowerDestroyedMessage(message.TerritoryIndex, message.CornerIndex, position));
        }

        public void OnMonsterSpawned(MonsterSpawnedMessage message)
        {
            _monsterPositions[message.MonsterId] = message.Position;
        }

        /// <summary>
        /// The pool republishes where every body stands each tick. Without this a tower kept firing at
        /// the spawn point — which is exactly where a freshly recruited guard was standing.
        /// </summary>
        public void OnMonsterPositions(MonsterPositionsMessage message)
        {
            _monsterPositions.Clear();
            for (int i = 0; i < message.Positions.Count; i++)
            {
                _monsterPositions[message.Positions[i].MonsterId] = message.Positions[i].Position;
            }
        }

        public void OnMonsterKilled(MonsterKilledMessage message)
        {
            _monsterPositions.Remove(message.MonsterId);
        }

        public void OnGameState(GameStateMessage message)
        {
            if (message.GameState != EnumManager.GameState.Playing)
            {
                return;
            }

            _model.Clear();
            _monsterPositions.Clear();

            // The launcher publishes the playing state before it wires the views; the other
            // controllers guard their view for the same reason.
            if (_view != null)
            {
                _view.ClearTowers();
            }
        }

        /// <summary>Every monster in range is shot at by the nearest tower that is off cooldown.</summary>
        private void OnTick(float deltaSeconds)
        {
            if (_model.Count == 0 || _monsterPositions.Count == 0)
            {
                return;
            }

            _model.TickCooldowns(deltaSeconds);
            _targets.Clear();
            _targets.AddRange(_monsterPositions.Keys);

            // A tower shot is a fireball that chases its target, so the view needs the live bodies.
            _view.SetTargets(_monsterPositions);

            for (int i = 0; i < _targets.Count; i++)
            {
                int monsterId = _targets[i];
                if (!_monsterPositions.TryGetValue(monsterId, out Vector2 target))
                {
                    continue;
                }

                int shooter = _model.FindShooterFor(target);
                if (shooter < 0)
                {
                    continue;
                }

                TowerState tower = _model.Get(shooter);
                float damage = _model.TryFire(shooter, target);
                if (damage <= 0f)
                {
                    continue;
                }

                _view.ShowShot(tower.Position, monsterId, target);
                Publish(new TowerFiredMessage(tower.Position, tower.AimAngle, target, damage));
                Publish(new RequestDamageMonsterMessage(monsterId, damage, target, DamageSource.Tower));
            }
        }
    }
}
