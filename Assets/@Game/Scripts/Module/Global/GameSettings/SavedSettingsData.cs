using UnityEngine;

namespace ProjectTA.Module.SaveSystem
{
    [System.Serializable]
    public class SavedSettingsData
    {
        [field: SerializeField]
        public bool IsGameInductionActive { get; set; } = true;
        [field: SerializeField]
        public bool IsSfxOn { get; set; } = true;
        [field: SerializeField]
        public bool IsBgmOn { get; set; } = true;
        /// <summary>GDD §15 accessibility: skip the kill freeze and other screen motion.</summary>
        [field: SerializeField]
        public bool ReduceMotion { get; set; } = false;
    }
}