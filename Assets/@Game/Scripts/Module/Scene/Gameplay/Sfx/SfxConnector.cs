using Agate.MVC.Base;
using ProjectTA.Message;

namespace ProjectTA.Module.Sfx
{
    /// <summary>Feeds the audio pass from the messages the other modules already publish.</summary>
    public class SfxConnector : BaseConnector
    {
        private readonly SfxController _sfx = new SfxController();

        public SfxController Controller => _sfx;

        protected override void Connect()
        {
            Subscribe<PlayerStatsChangedMessage>(_sfx.OnPlayerStatsChanged);

            Subscribe<MonsterDamagedMessage>(_sfx.OnMonsterDamaged);
            Subscribe<MonsterKilledMessage>(_sfx.OnMonsterKilled);
            Subscribe<BossSpawnedMessage>(_sfx.OnBossSpawned);
            Subscribe<BossDamagedMessage>(_sfx.OnBossDamaged);
            Subscribe<BossDefeatedMessage>(_sfx.OnBossDefeated);
            Subscribe<PlayerDiedMessage>(_sfx.OnPlayerDied);

            Subscribe<StatueDamagedMessage>(_sfx.OnStatueDamaged);
            Subscribe<StatueUpgradedMessage>(_sfx.OnStatueUpgraded);
            Subscribe<StatueDestroyedMessage>(_sfx.OnStatueDestroyed);
            Subscribe<TerritoryUnlockedMessage>(_sfx.OnTerritoryUnlocked);

            Subscribe<GuardBuiltMessage>(_sfx.OnGuardBuilt);
            Subscribe<GuardFiredMessage>(_sfx.OnGuardFired);
            Subscribe<TowerBuiltMessage>(_sfx.OnTowerBuilt);
            Subscribe<TowerFiredMessage>(_sfx.OnTowerFired);
            Subscribe<WallSegmentBuiltMessage>(_sfx.OnWallBuilt);
            Subscribe<TrapBuiltMessage>(_sfx.OnTrapBuilt);
            Subscribe<TrapTriggeredMessage>(_sfx.OnTrapTriggered);

            Subscribe<TreeChoppedMessage>(_sfx.OnTreeChopped);
            Subscribe<WeaponSwitchedMessage>(_sfx.OnWeaponSwitched);
            Subscribe<SkillCastMessage>(_sfx.OnSkillCast);
            Subscribe<SkillUpgradePanelToggledMessage>(_sfx.OnUpgradePanelToggled);
            Subscribe<GameStateMessage>(_sfx.OnGameState);

            Subscribe<ActionDeniedMessage>(_sfx.OnActionDenied);
        }

        protected override void Disconnect()
        {
            Unsubscribe<PlayerStatsChangedMessage>(_sfx.OnPlayerStatsChanged);

            Unsubscribe<MonsterDamagedMessage>(_sfx.OnMonsterDamaged);
            Unsubscribe<MonsterKilledMessage>(_sfx.OnMonsterKilled);
            Unsubscribe<BossSpawnedMessage>(_sfx.OnBossSpawned);
            Unsubscribe<BossDamagedMessage>(_sfx.OnBossDamaged);
            Unsubscribe<BossDefeatedMessage>(_sfx.OnBossDefeated);
            Unsubscribe<PlayerDiedMessage>(_sfx.OnPlayerDied);

            Unsubscribe<StatueDamagedMessage>(_sfx.OnStatueDamaged);
            Unsubscribe<StatueUpgradedMessage>(_sfx.OnStatueUpgraded);
            Unsubscribe<StatueDestroyedMessage>(_sfx.OnStatueDestroyed);
            Unsubscribe<TerritoryUnlockedMessage>(_sfx.OnTerritoryUnlocked);

            Unsubscribe<GuardBuiltMessage>(_sfx.OnGuardBuilt);
            Unsubscribe<GuardFiredMessage>(_sfx.OnGuardFired);
            Unsubscribe<TowerBuiltMessage>(_sfx.OnTowerBuilt);
            Unsubscribe<TowerFiredMessage>(_sfx.OnTowerFired);
            Unsubscribe<WallSegmentBuiltMessage>(_sfx.OnWallBuilt);
            Unsubscribe<TrapBuiltMessage>(_sfx.OnTrapBuilt);
            Unsubscribe<TrapTriggeredMessage>(_sfx.OnTrapTriggered);

            Unsubscribe<TreeChoppedMessage>(_sfx.OnTreeChopped);
            Unsubscribe<WeaponSwitchedMessage>(_sfx.OnWeaponSwitched);
            Unsubscribe<SkillCastMessage>(_sfx.OnSkillCast);
            Unsubscribe<SkillUpgradePanelToggledMessage>(_sfx.OnUpgradePanelToggled);
            Unsubscribe<GameStateMessage>(_sfx.OnGameState);

            Unsubscribe<ActionDeniedMessage>(_sfx.OnActionDenied);
        }
    }
}
