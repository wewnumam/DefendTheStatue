using Agate.MVC.Base;
using ProjectTA.Module.PlayerSkill;
using ProjectTA.Utility;
using UnityEngine;

namespace ProjectTA.Module.Statue
{
    /// <summary>What one statue level raises. Port of the reference game's upgrade ladder.</summary>
    public readonly struct StatueUpgradeEffect
    {
        /// <summary>Sentinel for the level-10 effect: every guard area gets its bonus foundations.</summary>
        public const int AllGuardAreas = -2;

        public StatueUpgradeEffect(
            int level,
            int unlockedTerritoryIndex,
            int guardArea,
            int guardSpawnCount,
            EnumManager.SkillSlot unlockedSkill,
            float maxHealthDelta,
            bool unlocksTeleport = false,
            int trapAreaIndex = -1)
        {
            Level = level;
            UnlockedTerritoryIndex = unlockedTerritoryIndex;
            GuardArea = guardArea;
            GuardSpawnCount = guardSpawnCount;
            UnlockedSkill = unlockedSkill;
            MaxHealthDelta = maxHealthDelta;
            UnlocksTeleport = unlocksTeleport;
            TrapAreaIndex = trapAreaIndex;
        }

        public int Level { get; }
        public int UnlockedTerritoryIndex { get; }

        /// <summary>Guard area the foundations belong to: 0 inner, 1 outer, 2 perimeter.</summary>
        public int GuardArea { get; }

        /// <summary>How many foundations this level adds to <see cref="GuardArea"/>.</summary>
        public int GuardSpawnCount { get; }

        public EnumManager.SkillSlot UnlockedSkill { get; }
        public float MaxHealthDelta { get; }

        /// <summary>GDD §5/§11: level 9 opens the teleport pods.</summary>
        public bool UnlocksTeleport { get; }

        /// <summary>Trap area unlocked by this level, or -1. Level 4 opens area 1, level 7 area 2.</summary>
        public int TrapAreaIndex { get; }

        public bool UnlocksTerritory => UnlockedTerritoryIndex >= 0;
        public bool SpawnsGuardFoundations => GuardSpawnCount > 0;
        public bool UnlocksSkill => UnlockedSkill != EnumManager.SkillSlot.None;
        public bool UnlocksTrap => TrapAreaIndex >= 0;
    }

    /// <summary>
    /// Statue health, level and the upgrade ladder, straight from GDD §5: ten levels, HP 50 with +10
    /// per level (so level 10 is 140), and the published essence price for each target level.
    /// </summary>
    public class StatueModel : BaseModel
    {
        public const int MaxLevel = 10;
        public const int MinLevel = 1;
        public const float BaseMaxHealth = 50f;
        public const float HealthPerLevel = 10f;

        /// <summary>Indexed by target level, so UpgradeCosts[2] is the price of reaching level 2.</summary>
        private static readonly int[] UpgradeCosts = { 0, 0, 20, 25, 40, 50, 60, 70, 90, 110, 140 };

        /// <summary>
        /// The unlock table: 2 guard area 1, 3 walls/towers area 1 + skill 1, 4 traps area 1,
        /// 5 guard area 2 + skill 2, 6 walls/towers area 2, 7 traps area 2 + skill 3,
        /// 8 guard area 3, 9 teleport + skill 4, 10 three more foundations in every area.
        /// </summary>
        private static readonly StatueUpgradeEffect[] Effects =
        {
            new StatueUpgradeEffect(1, -1, -1, 0, EnumManager.SkillSlot.None, 0f),
            new StatueUpgradeEffect(2, -1, 0, 3, EnumManager.SkillSlot.None, HealthPerLevel),
            new StatueUpgradeEffect(3, -1, -1, 0, EnumManager.SkillSlot.Skill1, HealthPerLevel),
            new StatueUpgradeEffect(4, -1, -1, 0, EnumManager.SkillSlot.None, HealthPerLevel, false, 0),
            new StatueUpgradeEffect(5, -1, 1, 6, EnumManager.SkillSlot.Skill2, HealthPerLevel),
            new StatueUpgradeEffect(6, 1, -1, 0, EnumManager.SkillSlot.None, HealthPerLevel),
            new StatueUpgradeEffect(7, -1, -1, 0, EnumManager.SkillSlot.Skill3, HealthPerLevel, false, 1),
            new StatueUpgradeEffect(8, -1, 2, 6, EnumManager.SkillSlot.None, HealthPerLevel),
            new StatueUpgradeEffect(9, -1, -1, 0, EnumManager.SkillSlot.Skill4, HealthPerLevel, true),
            new StatueUpgradeEffect(10, -1, StatueUpgradeEffect.AllGuardAreas, 3, EnumManager.SkillSlot.None, HealthPerLevel)
        };

        public int Level { get; private set; } = MinLevel;
        public float MaxHealth { get; private set; } = BaseMaxHealth;
        public float Health { get; private set; } = BaseMaxHealth;

        /// <summary>
        /// Running total of guard foundations the ladder has handed out. Guards themselves are
        /// deferred, but the level 4 and 6 gates count them, so the tally has to live somewhere.
        /// </summary>
        public int GuardFoundationsSpawned { get; private set; }

        public bool IsMaxLevel => Level >= MaxLevel;
        public bool IsAlive => Health > 0f;

        /// <summary>GDD §5 price list: what the next level costs, charged before the level rises.</summary>
        public int UpgradeCost => GetUpgradeCost(Level);

        /// <summary>Price of reaching level + 1, for UI that only knows the current level.</summary>
        public static int GetUpgradeCost(int level)
        {
            if (level >= MaxLevel)
            {
                return 0;
            }

            return UpgradeCosts[Mathf.Clamp(level + 1, MinLevel, MaxLevel)];
        }

        public static StatueUpgradeEffect GetEffect(int level)
        {
            int index = Mathf.Clamp(level, MinLevel, MaxLevel) - 1;
            return Effects[index];
        }

        public void Reset()
        {
            Level = MinLevel;
            MaxHealth = BaseMaxHealth;
            Health = BaseMaxHealth;
            GuardFoundationsSpawned = 0;
            SetDataAsDirty();
        }

        public bool CanUpgrade(int essence)
        {
            return !IsMaxLevel && essence >= UpgradeCost;
        }

        /// <summary>Raises the level and applies that level's health bump. Caller pays the cost.</summary>
        public StatueUpgradeEffect Upgrade()
        {
            if (IsMaxLevel)
            {
                return Effects[MaxLevel - 1];
            }

            Level++;
            StatueUpgradeEffect effect = GetEffect(Level);
            GuardFoundationsSpawned += effect.GuardSpawnCount
                * (effect.GuardArea == StatueUpgradeEffect.AllGuardAreas ? 3 : 1);
            if (effect.MaxHealthDelta > 0f)
            {
                MaxHealth += effect.MaxHealthDelta;
                Health += effect.MaxHealthDelta;
            }

            SetDataAsDirty();
            return effect;
        }

        /// <summary>Returns false when the statue was already destroyed.</summary>
        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return false;
            }

            Health = Mathf.Max(0f, Health - amount);
            SetDataAsDirty();
            return true;
        }

        public void Heal(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            Health = Mathf.Min(MaxHealth, Health + amount);
            SetDataAsDirty();
        }
    }
}
