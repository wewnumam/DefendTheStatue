using ProjectTA.Module.AdaptiveAi;
using ProjectTA.Module.Statue;
using ProjectTA.Module.Territory;
using UnityEngine;

namespace ProjectTA.Module.Build
{
    /// <summary>What the build menu asks for. Any keeps the original "nearest legal slot" key.</summary>
    public enum BuildKind
    {
        Any = 0,
        Tower = 1,
        Wall = 2,
        Guard = 3,
        Trap = 4
    }

    /// <summary>
    /// Build and upgrade gates, ported one to one from the reference game's canBuild* and
    /// canUpgradeToLevel functions. Pure rules, so every branch is testable.
    /// </summary>
    public static class BuildRules
    {
        // GDD §12 economy, in essence.
        public const int TowerCost = 20;
        public const int WallSegmentCost = 20;
        public const int SpikeTrapCost = 5;
        public const int GuardCostLevel3 = 20;
        public const int GuardCostLevel5 = 25;
        public const int GuardCostLevel10 = 30;

        /// <summary>Menu label price for one build kind; the guard figure is the cheapest tier.</summary>
        public static int CostOf(BuildKind kind)
        {
            switch (kind)
            {
                case BuildKind.Tower:
                    return TowerCost;
                case BuildKind.Wall:
                    return WallSegmentCost;
                case BuildKind.Guard:
                    return GuardCostLevel3;
                case BuildKind.Trap:
                    return SpikeTrapCost;
                default:
                    return 0;
            }
        }

        /// <summary>Statue ladder: walls and towers of area 1 open at level 3, area 2 at level 6.</summary>
        public static bool CanBuildTowerAt(int territoryIndex, int statueLevel)
        {
            switch (territoryIndex)
            {
                case 0:
                    return statueLevel >= 3;
                case 1:
                    return statueLevel >= 6;
                default:
                    return false;
            }
        }

        /// <summary>Statue ladder: spike traps of area 1 open at level 4, area 2 at level 7.</summary>
        public static bool CanBuildTrapAt(int territoryIndex, int statueLevel)
        {
            switch (territoryIndex)
            {
                case 0:
                    return statueLevel >= 4;
                case 1:
                    return statueLevel >= 7;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Walls need the territory unlocked, every tower on it built, and for the second ring the
        /// inner ring's walls finished first.
        /// </summary>
        public static bool CanBuildWallSegmentAt(TerritoryState territory, bool innerTerritoryAllWallsBuilt)
        {
            if (territory == null || !territory.Unlocked || !territory.AllTowersBuilt)
            {
                return false;
            }

            return territory.Index != 1 || innerTerritoryAllWallsBuilt;
        }

        /// <summary>Four spike traps fill every wall gap of a ring.</summary>
        public const int TrapsPerArea = 4;

        /// <summary>
        /// Upgrade ladder, one requirement per target level, ordered the way the unlock table hands
        /// the features out: guards, walls, traps, then the perimeter guards, then kills. Levels 8
        /// and 9 accept either the boss kill or the kill count; level 10 demands both.
        /// </summary>
        public static bool CanUpgradeToLevel(
            int nextLevel,
            bool territory0AllWallsBuilt,
            int guardCountAtLevel3,
            bool territory1AllWallsBuilt,
            int guardCountAtLevel5,
            int monstersKilled,
            bool bossDefeated = false,
            int trapsArea1Built = 0)
        {
            switch (nextLevel)
            {
                case 2:
                    return true;
                case 3:
                    return guardCountAtLevel3 >= 3;
                case 4:
                    return territory0AllWallsBuilt;
                case 5:
                    return trapsArea1Built >= TrapsPerArea;
                case 6:
                    return guardCountAtLevel5 >= 6;
                case 7:
                    return monstersKilled >= 100;
                case 8:
                    return bossDefeated || monstersKilled >= 150;
                case 9:
                    return bossDefeated || monstersKilled >= 200;
                case 10:
                    return bossDefeated && monstersKilled >= 250;
                default:
                    return false;
            }
        }

        /// <summary>
        /// GDD §2/§7 spawn mix: Stackers in the first four minutes, Waltroys join for the middle phase,
        /// and every role is on the field after eight minutes. Roll is a 0..1 uniform.
        /// </summary>
        public static Utility.EnumManager.MonsterKind PickMonsterKind(float gameSeconds, float roll)
        {
            return PickMonsterKind(gameSeconds, roll, 0f, 0f);
        }

        /// <summary>
        /// GDD §14: the adaptive scores bend the spawn mix. Turtle play adds Waltroys (siege) and
        /// guard-led play adds Deasors (the guard hunter); the phase base weights stay the GDD ladder.
        /// </summary>
        public static Utility.EnumManager.MonsterKind PickMonsterKind(
            float gameSeconds, float roll, float turtleScore, float guardScore)
        {
            float stacker;
            float waltroy;
            float deasor;

            if (gameSeconds < 240f)
            {
                stacker = 1f;
                waltroy = 0f;
                deasor = 0f;
            }
            else if (gameSeconds < 480f)
            {
                stacker = 0.75f;
                waltroy = 0.25f;
                deasor = 0f;
            }
            else
            {
                stacker = 0.5f;
                waltroy = 0.3f;
                deasor = 0.2f;
            }

            waltroy += 0.35f * Mathf.Clamp01(turtleScore);
            deasor += 0.25f * Mathf.Clamp01(guardScore);

            float total = waltroy + deasor;
            if (total > 0.95f)
            {
                waltroy = waltroy / total * 0.95f;
                deasor = deasor / total * 0.95f;
            }

            stacker = 1f - waltroy - deasor;
            if (roll < stacker)
            {
                return Utility.EnumManager.MonsterKind.Stacker;
            }

            return roll < stacker + waltroy
                ? Utility.EnumManager.MonsterKind.Waltroy
                : Utility.EnumManager.MonsterKind.Deasor;
        }

        /// <summary>
        /// ASA: the role the adaptive window settled on. Called only for a non-Balanced profile — a
        /// Balanced verdict hands the mix back to the FSA phase table above.
        /// </summary>
        public static Utility.EnumManager.MonsterKind PickMonsterKind(AdaptiveProfile profile)
        {
            switch (profile)
            {
                case AdaptiveProfile.WallCamp:
                    return Utility.EnumManager.MonsterKind.Waltroy;
                case AdaptiveProfile.GuardReliant:
                    return Utility.EnumManager.MonsterKind.Deasor;
                case AdaptiveProfile.StatueCamp:
                    // GDD §14: turtle play (camping the statue) pulls the siege role, not more swarm.
                    return Utility.EnumManager.MonsterKind.Waltroy;
                default:
                    return Utility.EnumManager.MonsterKind.Stacker;
            }
        }

        /// <summary>Reference game: max(40, 180 - minutes * 14) frames between spawns.</summary>
        public static int GetSpawnIntervalFrames(float gameSeconds)
        {
            float minutes = gameSeconds / 60f;
            return Mathf.Max(40, Mathf.FloorToInt(180f - minutes * 14f));
        }
    }
}
