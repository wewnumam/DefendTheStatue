using System.Collections.Generic;
using Agate.MVC.Base;
using ProjectTA.Message;
using ProjectTA.Utility;
using UnityEngine;

namespace ProjectTA.Module.Sfx
{
    /// <summary>
    /// The gameplay audio pass. It owns no objects: it listens to the messages the other modules
    /// already publish and answers with a clip from Resources/Audio. Repeats of the same clip inside
    /// its throttle window are dropped, because a sword sweep hits several monsters in one frame.
    /// </summary>
    public class SfxController : BaseController<SfxController>
    {
        private const float SwordThrottle = 0.07f;
        private const float ImpactThrottle = 0.12f;
        private const float CoinThrottle = 0.15f;

        private static readonly string[] Slices = { "swipe", "sweep_quick_1_1" };
        private static readonly string[] FleshHits = { "hit_muffled_1", "hit_muffled_2_1" };
        private static readonly string[] Kills = { "splat_quick", "crunch_splat_2" };
        private static readonly string[] StoneHits = { "stone_on_stone_1", "stone_scrape_1" };
        private static readonly string[] HeavyHits = { "impact_heavy_dull_1", "impact_heavy_dull_2_1" };
        private static readonly string[] Coins = { "coin_2", "coins_gather_quick" };
        private static readonly string[] BowEquips = { "weapon_equip", "weapon_equip_short" };
        private static readonly string[] SwordDraws = { "weapon_pick_up", "sword_unsheath" };
        private static readonly string[] Chopping = { "leaves_chop_1", "wood_scrape_1_1" };

        private readonly Dictionary<string, float> _lastPlay = new Dictionary<string, float>();
        private int _lastEssence;

        /// <summary>The mixer lives on the scene's settings view, so the launcher hands it over here.</summary>
        public void SetMixer(UnityEngine.Audio.AudioMixer mixer)
        {
            SfxPlayer.SetMixer(mixer);
        }

        #region PLAYER

        public void OnPlayerStatsChanged(PlayerStatsChangedMessage message)
        {
            if (message.Essence > _lastEssence)
            {
                PlayThrottled("coins", CoinThrottle, () => SfxPlayer.PlayOneOf(0.55f, Coins));
            }

            _lastEssence = message.Essence;
        }

        /// <summary>Bow in hand takes the strap-and-quiver clip; the sword comes out of the sheath.</summary>
        public void OnWeaponSwitched(WeaponSwitchedMessage message)
        {
            SfxPlayer.PlayOneOf(0.6f, message.Weapon == EnumManager.WeaponKind.Bow ? BowEquips : SwordDraws);
        }

        #endregion

        #region COMBAT

        public void OnMonsterDamaged(MonsterDamagedMessage message)
        {
            PlayThrottled("monsterHit", SwordThrottle, () => SfxPlayer.PlayOneOf(0.5f, FleshHits));
        }

        public void OnMonsterKilled(MonsterKilledMessage message)
        {
            PlayThrottled("kill", 0.05f, () => SfxPlayer.PlayOneOf(0.55f, Kills));
        }

        public void OnBossSpawned(BossSpawnedMessage message)
        {
            SfxPlayer.Play("horror_sting", 0.8f);
        }

        public void OnBossDamaged(BossDamagedMessage message)
        {
            PlayThrottled("bossHit", ImpactThrottle, () => SfxPlayer.PlayOneOf(0.7f, HeavyHits));
        }

        public void OnBossDefeated(BossDefeatedMessage message)
        {
            SfxPlayer.Play("brass_level_complete", 0.9f);
        }

        public void OnPlayerDied(PlayerDiedMessage message)
        {
            SfxPlayer.Play("hurt", 0.9f, 0.9f);
        }

        #endregion

        #region STATUE

        public void OnStatueDamaged(StatueDamagedMessage message)
        {
            PlayThrottled("statueHit", 0.2f, () => SfxPlayer.PlayOneOf(0.8f, StoneHits));
        }

        public void OnStatueUpgraded(StatueUpgradedMessage message)
        {
            SfxPlayer.PlayOneOf(0.7f, "stone_push_medium", "power_up");
            SfxPlayer.Play("coin_3", 0.35f, 1.05f);
        }

        public void OnStatueDestroyed(StatueDestroyedMessage message)
        {
            SfxPlayer.Play("wooden_door_break_1", 1f);
            SfxPlayer.Play("stone_rumble_1", 0.9f, 0.9f);
        }

        public void OnTerritoryUnlocked(TerritoryUnlockedMessage message)
        {
            SfxPlayer.Play("power_up_2", 0.7f);
        }

        #endregion

        #region BUILD

        public void OnGuardBuilt(GuardBuiltMessage message)
        {
            SfxPlayer.Play("item_equip", 0.7f);
        }

        public void OnTowerBuilt(TowerBuiltMessage message)
        {
            SfxPlayer.PlayOneOf(0.7f, "bricks_place_1", "wood_on_wood_1");
        }

        public void OnWallBuilt(WallSegmentBuiltMessage message)
        {
            SfxPlayer.PlayOneOf(0.65f, "bricks_drop_1", "stone_on_stone_1");
        }

        public void OnTrapBuilt(TrapBuiltMessage message)
        {
            SfxPlayer.Play("slide_and_click", 0.6f);
        }

        public void OnTrapTriggered(TrapTriggeredMessage message)
        {
            SfxPlayer.Play("metal_clang", 0.75f, 1.1f);
        }

        public void OnGuardFired(GuardFiredMessage message)
        {
            PlayThrottled("guardFire", 0.1f, () => SfxPlayer.Play("throw", 0.45f, 1.1f));
        }

        public void OnTowerFired(TowerFiredMessage message)
        {
            PlayThrottled("towerFire", 0.12f, () => SfxPlayer.Play("whoosh_1", 0.45f, 0.95f));
        }

        #endregion

        #region SKILLS AND UI

        public void OnTreeChopped(TreeChoppedMessage message)
        {
            SfxPlayer.PlayOneOf(0.7f, Chopping);
        }

        public void OnSkillCast(SkillCastMessage message)
        {
            if (message.Weapon == EnumManager.WeaponKind.Bow)
            {
                SfxPlayer.Play("elastic_twang", 0.6f);
                return;
            }

            SfxPlayer.PlayOneOf(0.6f, Slices);
        }

        public void OnUpgradePanelToggled(SkillUpgradePanelToggledMessage message)
        {
            if (message.IsOpen)
            {
                SfxPlayer.Play("book_open", 0.7f);
                return;
            }

            SfxPlayer.Play("book_close", 0.7f);
        }

        /// <summary>
        /// A refused press. No error buzz ships in the clip pack, so this is the click pitched down; swap the
        /// clip once the pack grows a proper negative cue.
        /// </summary>
        public void OnActionDenied(ActionDeniedMessage message)
        {
            PlayThrottled("denied", 0.2f, () => SfxPlayer.Play("slide_and_click", 0.5f, 0.65f));
        }

        public void OnGameState(GameStateMessage message)
        {
            switch (message.GameState)
            {
                case EnumManager.GameState.GameWin:
                    SfxPlayer.Play("brass_level_complete", 0.9f);
                    break;
                case EnumManager.GameState.GameOver:
                    SfxPlayer.Play("brass_defeated", 0.9f);
                    break;
            }
        }

        #endregion

        private void PlayThrottled(string key, float window, System.Action play)
        {
            float now = Time.unscaledTime;
            if (_lastPlay.TryGetValue(key, out float last) && now - last < window)
            {
                return;
            }

            _lastPlay[key] = now;
            play();
        }
    }
}
