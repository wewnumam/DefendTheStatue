using Agate.MVC.Base;
using ProjectTA.Message;

namespace ProjectTA.Module.Build
{
    public class BuildConnector : BaseConnector
    {
        private readonly BuildController _build = new BuildController();

        protected override void Connect()
        {
            Subscribe<TerritoryUnlockedMessage>(_build.OnTerritoryUnlocked);
            Subscribe<StatueUpgradedMessage>(_build.OnStatueUpgraded);
            Subscribe<PlayerStatsChangedMessage>(_build.OnPlayerStatsChanged);
            Subscribe<TowerBuiltMessage>(_build.OnTowerBuilt);
            Subscribe<TowerDestroyedMessage>(_build.OnTowerDestroyed);
            Subscribe<WallSegmentBuiltMessage>(_build.OnWallSegmentBuilt);
            Subscribe<WallDestroyedMessage>(_build.OnWallDestroyed);
            Subscribe<TrapBuiltMessage>(_build.OnTrapBuilt);
            Subscribe<GuardBuiltMessage>(_build.OnGuardBuilt);
            Subscribe<CheatToggledMessage>(_build.OnCheatToggled);
            Subscribe<DevBuildAllMessage>(_build.OnDevBuildAll);
            Subscribe<GameStateMessage>(_build.OnGameState);
        }

        protected override void Disconnect()
        {
            Unsubscribe<TerritoryUnlockedMessage>(_build.OnTerritoryUnlocked);
            Unsubscribe<StatueUpgradedMessage>(_build.OnStatueUpgraded);
            Unsubscribe<PlayerStatsChangedMessage>(_build.OnPlayerStatsChanged);
            Unsubscribe<TowerBuiltMessage>(_build.OnTowerBuilt);
            Unsubscribe<TowerDestroyedMessage>(_build.OnTowerDestroyed);
            Unsubscribe<WallSegmentBuiltMessage>(_build.OnWallSegmentBuilt);
            Unsubscribe<WallDestroyedMessage>(_build.OnWallDestroyed);
            Unsubscribe<TrapBuiltMessage>(_build.OnTrapBuilt);
            Unsubscribe<GuardBuiltMessage>(_build.OnGuardBuilt);
            Unsubscribe<CheatToggledMessage>(_build.OnCheatToggled);
            Unsubscribe<DevBuildAllMessage>(_build.OnDevBuildAll);
            Unsubscribe<GameStateMessage>(_build.OnGameState);
        }
    }
}
