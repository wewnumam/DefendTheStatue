using Agate.MVC.Base;
using ProjectTA.Message;
using ProjectTA.Module.SaveSystem;
using ProjectTA.Utility;
using UnityEngine;

namespace ProjectTA.Module.Settings
{
    public class SettingsController : ObjectController<SettingsController, SettingsView>
    {
        private bool _initialSfx, _initialBgm, _initialReduceMotion;

        private const float MUTED_VOLUME = -80f;
        private const float NORMAL_VOLUME = 0f;

        public void InitModel(IGameSettingsModel gameSettings)
        {
            if (!ValidateGameSettings(gameSettings))
            {
                return;
            }

            _initialSfx = gameSettings.SavedSettingsData.IsSfxOn;
            _initialBgm = gameSettings.SavedSettingsData.IsBgmOn;
            _initialReduceMotion = gameSettings.SavedSettingsData.ReduceMotion;
        }

        public override void SetView(SettingsView view)
        {
            base.SetView(view);
            view.SetCallbacks(OnSfx, OnBgm, OnReduceMotion);

            // Setting the state publishes it: the gameplay scene loads after the menu, and its own settings
            // view is how the flag crosses over.
            if (view.ReduceMotionToggle != null)
            {
                view.ReduceMotionToggle.isOn = _initialReduceMotion;
            }

            view.SfxToggle.isOn = _initialSfx;
            OnSfx(_initialSfx);
            view.BgmToggle.isOn = _initialBgm;
            OnBgm(_initialBgm);
            OnReduceMotion(_initialReduceMotion);
        }

        #region PRIVATE METHOD

        private bool ValidateGameSettings(IGameSettingsModel gameSettings)
        {
            if (gameSettings == null)
                return LogError("GAMESETTINGS IS NULL");

            if (gameSettings.SavedSettingsData == null)
                return LogError("SAVEDSETTINGSDATA IS NULL");

            return true;
        }

        private bool LogError(string message)
        {
            Debug.LogError(message);
            return false;
        }

        #endregion

        #region CALLBACK LISTENER

        private void OnSfx(bool isOn)
        {
            _view.AudioMixer.SetFloat(TagManager.MIXER_SFX_VOLUME, isOn ? NORMAL_VOLUME : MUTED_VOLUME);
            Publish(new ToggleSfxMessage(isOn));
        }

        private void OnBgm(bool isOn)
        {
            _view.AudioMixer.SetFloat(TagManager.MIXER_BGM_VOLUME, isOn ? NORMAL_VOLUME : MUTED_VOLUME);
            Publish(new ToggleBgmMessage(isOn));
        }

        /// <summary>
        /// GDD §15 accessibility. Nothing here draws the effect: the run reads the published flag and drops
        /// its kill freeze and damage-number drift, and the saved copy carries it to the next launch.
        /// </summary>
        private void OnReduceMotion(bool isOn)
        {
            Publish(new ToggleReduceMotionMessage(isOn));
        }

        #endregion
    }
}