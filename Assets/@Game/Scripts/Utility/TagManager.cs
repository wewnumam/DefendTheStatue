namespace ProjectTA.Utility
{
    public static class TagManager
    {
        public const string DEV_ENCRYPTIONKEY = "ezBH5qCQLvLsq4EWXaZIpL9ZODtSolhc";
        public const string DEV_ENCRYPTIONIV = "ggKvRG7omWhzGEYe";

        public const string SCENE_MAINMENU = "MainMenu";
        public const string SCENE_GAMEPLAY = "Gameplay";
        public const string SCENE_SPLASHSCREEN = "SplashScreen";
       
        public const string TAG_PLAYER = "Player";

        /// <summary>
        /// GDD §6/§10: a tree blocks the player, never the walk. The two physics layers exist only so
        /// a monster can path through a forest instead of grinding into the first trunk and stopping.
        /// </summary>
        public const int LAYER_TREE = 8;
        public const int LAYER_MONSTER = 9;

        public const string ANIM_IDLE = "Idle";
        public const string ANIM_WALK = "Walk";

        public const string KEY_VERSION = "version";

        public const string MIXER_MASTER_VOLUME = "MasterVolume";
        public const string MIXER_SFX_VOLUME = "SfxVolume";
        public const string MIXER_BGM_VOLUME = "BgmVolume";

        public const string FILENAME_SAVEDGAMESETTINGS = "SavedGameSettings";

        public const string SO_LEVELCOLLECTION = "LevelCollection";
        public const string SO_GAMECONSTANTS = "GameConstants";
    }
}