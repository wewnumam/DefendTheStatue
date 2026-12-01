using Agate.MVC.Base;
using ProjectTA.Message;
using ProjectTA.Module.GameConstants;
using ProjectTA.Utility;
using UnityEngine;

namespace ProjectTA.Module.Territory
{
    /// <summary>
    /// Ring unlock and build bookkeeping. It listens to what was built rather than being told by
    /// the build module, so either side can be replaced without the other noticing.
    /// </summary>
    public class TerritoryController : ObjectController<TerritoryController, TerritoryModel, TerritoryView>
    {
        public void InitModel(IGameConstantsModel gameConstants)
        {
            if (gameConstants == null || gameConstants.GameConstants == null)
            {
                Debug.LogError("GAMECONSTANTS IS NULL");
                return;
            }

            _model.SetLayout(new TerritoryLayout(gameConstants.GameConstants.TerritoryConstants));
        }

        public override void SetView(TerritoryView view)
        {
            base.SetView(view);
            _model.Reset();
            view.ClearWalls();
            view.Refresh(_model);
        }

        public void OnTerritoryUnlocked(TerritoryUnlockedMessage message)
        {
            _model.Unlock(message.TerritoryIndex);
            _view.Refresh(_model);
        }

        public void OnTowerBuilt(TowerBuiltMessage message)
        {
            _model.MarkTowerBuilt(message.TerritoryIndex, message.CornerIndex);
        }

        public void OnWallSegmentBuilt(WallSegmentBuiltMessage message)
        {
            _model.MarkWallSegmentBuilt(message.TerritoryIndex, message.SegmentIndex);
            _view.AddWall(
                message.TerritoryIndex, message.SegmentIndex, message.Start, message.End,
                _model.Layout.Constants.WallThickness);
        }

        /// <summary>
        /// GDD §9: health lives in the model so a rebuilt segment starts at 100 again. The view drops
        /// only the broken body; the other seven segments and their colliders stay up.
        /// </summary>
        public void OnRequestWallDamage(RequestWallDamageMessage message)
        {
            TerritoryState territory = _model.Get(message.TerritoryIndex);
            if (territory == null || message.SegmentIndex < 0
                || message.SegmentIndex >= TerritoryState.WallSegmentCount
                || !territory.WallSegmentsBuilt[message.SegmentIndex])
            {
                return;
            }

            bool destroyed = _model.DamageWall(
                message.TerritoryIndex, message.SegmentIndex, message.Amount);

            Publish(new WallDamagedMessage(
                message.TerritoryIndex, message.SegmentIndex, message.HitPosition,
                territory.WallHealth[message.SegmentIndex], territory.WallMaxHealth));

            if (!destroyed)
            {
                return;
            }

            _view.RemoveWall(message.TerritoryIndex, message.SegmentIndex);
            Publish(new WallDestroyedMessage(
                message.TerritoryIndex, message.SegmentIndex, message.HitPosition));
        }

        public void OnGameState(GameStateMessage message)
        {
            if (message.GameState == EnumManager.GameState.Playing)
            {
                _model.Reset();
                if (_view != null)
                {
                    _view.ClearWalls();
                    _view.Refresh(_model);
                }
            }
        }
    }
}
