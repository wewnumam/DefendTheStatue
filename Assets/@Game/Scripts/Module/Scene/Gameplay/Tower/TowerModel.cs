using System.Collections.Generic;
using Agate.MVC.Base;
using ProjectTA.Module.GameConstants;
using ProjectTA.Utility;
using UnityEngine;

namespace ProjectTA.Module.Tower
{
    /// <summary>One built tower. Footprint, reach, cadence and damage all come from TowerConstants.</summary>
    public class TowerState
    {
        public TowerState(Vector2 position, int territoryIndex, int cornerIndex, TowerConstants constants)
        {
            Position = position;
            TerritoryIndex = territoryIndex;
            CornerIndex = cornerIndex;
            Constants = constants;
            MaxHealth = constants.Health;
            Health = MaxHealth;
        }

        public TowerConstants Constants { get; }

        public Vector2 Position { get; }
        public int TerritoryIndex { get; }
        public int CornerIndex { get; }
        public float MaxHealth { get; }
        public float Health { get; private set; }
        public bool IsDestroyed => Health <= 0f;

        /// <summary>GDD §9: a tower has 40 HP. Returns true on the hit that destroys it.</summary>
        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDestroyed)
            {
                return false;
            }

            Health = Mathf.Max(0f, Health - amount);
            return IsDestroyed;
        }
        public float AttackRangeSquared => Constants.AttackRange * Constants.AttackRange;
        public float CooldownRemaining { get; set; }
        public float AimAngle { get; set; }

        public bool IsReadyToFire => CooldownRemaining <= 0f;

        public void Tick(float deltaSeconds)
        {
            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - deltaSeconds);
            }
        }

        /// <summary>Restarts the reference cadence.</summary>
        public void StartCooldown()
        {
            CooldownRemaining = GameTime.FramesToSeconds(Constants.AttackRateFrames);
        }
    }

    public class TowerModel : BaseModel
    {
        private readonly List<TowerState> _towers = new List<TowerState>();

        /// <summary>Defaults match the reference asset, so unit tests need no asset.</summary>
        private TowerConstants _constants = new TowerConstants();

        public TowerConstants Constants => _constants;

        public void SetTowerConstants(TowerConstants constants)
        {
            if (constants != null)
            {
                _constants = constants;
            }

            SetDataAsDirty();
        }

        public IReadOnlyList<TowerState> Towers => _towers;
        public int Count => _towers.Count;

        public TowerState Get(int index)
        {
            return index >= 0 && index < _towers.Count ? _towers[index] : null;
        }

        public void Add(Vector2 position, int territoryIndex, int cornerIndex)
        {
            _towers.Add(new TowerState(position, territoryIndex, cornerIndex, _constants));
            SetDataAsDirty();
        }

        /// <summary>Slot lookup: destruction and rebuild both name a tower by territory + corner.</summary>
        public int FindIndex(int territoryIndex, int cornerIndex)
        {
            for (int i = 0; i < _towers.Count; i++)
            {
                if (_towers[i].TerritoryIndex == territoryIndex && _towers[i].CornerIndex == cornerIndex)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>GDD §9: returns true when this hit destroyed the tower. Health is untouched on a bad slot.</summary>
        public bool Damage(int index, float amount, out TowerState tower)
        {
            tower = Get(index);
            if (tower == null)
            {
                return false;
            }

            bool destroyed = tower.ApplyDamage(amount);
            SetDataAsDirty();
            return destroyed;
        }

        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _towers.Count)
            {
                return;
            }

            _towers.RemoveAt(index);
            SetDataAsDirty();
        }

        public void TickCooldowns(float deltaSeconds)
        {
            for (int i = 0; i < _towers.Count; i++)
            {
                _towers[i].Tick(deltaSeconds);
            }
        }

        /// <summary>
        /// First tower that can hit the target: the reference game walks its tower list in order and
        /// fires every tower whose cooldown has run out.
        /// </summary>
        public int FindShooterFor(Vector2 targetPosition)
        {
            for (int i = 0; i < _towers.Count; i++)
            {
                TowerState tower = _towers[i];
                if (!tower.IsReadyToFire)
                {
                    continue;
                }

                if ((targetPosition - tower.Position).sqrMagnitude <= tower.AttackRangeSquared)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Fires when in range and off cooldown; returns the damage dealt, else 0.</summary>
        public float TryFire(int index, Vector2 targetPosition)
        {
            TowerState tower = Get(index);
            if (tower == null || !tower.IsReadyToFire)
            {
                return 0f;
            }

            Vector2 toTarget = targetPosition - tower.Position;
            if (toTarget.sqrMagnitude > tower.AttackRangeSquared)
            {
                return 0f;
            }

            tower.AimAngle = Mathf.Atan2(toTarget.y, toTarget.x);
            tower.StartCooldown();
            SetDataAsDirty();
            return _constants.Damage;
        }

        public void Clear()
        {
            _towers.Clear();
            SetDataAsDirty();
        }
    }
}