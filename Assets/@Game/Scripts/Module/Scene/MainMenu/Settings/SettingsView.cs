using Agate.MVC.Base;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ProjectTA.Module.Settings
{
    public class SettingsView : BaseView
    {
        [field: SerializeField]
        public Toggle SfxToggle { get; set; }
        [field: SerializeField]
        public Toggle BgmToggle { get; set; }
        [field: SerializeField]
        public AudioMixer AudioMixer { get; set; }

        /// <summary>
        /// GDD §15 accessibility. The prefab carries two rows and this one is built in Awake: a third
        /// authored row means hand-writing a Toggle block per graphic in the prefab YAML, which the Editor
        /// does in one click. Replace this with an authored row when the Editor is open.
        /// </summary>
        public Toggle ReduceMotionToggle { get; private set; }

        private Graphic _reduceMotionMark;

        private void Awake()
        {
            ReduceMotionToggle = BuildReduceMotionToggle();
        }

        public void SetCallbacks(UnityAction<bool> sfx, UnityAction<bool> bgm, UnityAction<bool> reduceMotion)
        {
            SfxToggle.onValueChanged.RemoveAllListeners();
            SfxToggle.onValueChanged.AddListener(sfx);

            BgmToggle.onValueChanged.RemoveAllListeners();
            BgmToggle.onValueChanged.AddListener(bgm);

            if (ReduceMotionToggle == null)
            {
                return;
            }

            ReduceMotionToggle.onValueChanged.RemoveAllListeners();
            ReduceMotionToggle.onValueChanged.AddListener(isOn =>
            {
                ApplyReduceMotionVisual(isOn);
                reduceMotion(isOn);
            });
            ApplyReduceMotionVisual(ReduceMotionToggle.isOn);
        }

        private void ApplyReduceMotionVisual(bool isOn)
        {
            if (_reduceMotionMark != null)
            {
                _reduceMotionMark.enabled = isOn;
            }
        }

        /// <summary>
        /// One row under the existing toggles: same size, same parent, so the layout group places it. Built
        /// from plain Images because the authored toggle art belongs to the prefab this row is not part of.
        /// </summary>
        private Toggle BuildReduceMotionToggle()
        {
            Toggle template = SfxToggle != null ? SfxToggle : BgmToggle;
            if (template == null || template.transform.parent == null)
            {
                return null;
            }

            var row = new GameObject("ReduceMotionToggle", typeof(RectTransform), typeof(Toggle));
            var rowRect = (RectTransform)row.transform;
            rowRect.SetParent(template.transform.parent, false);
            rowRect.localScale = Vector3.one;
            rowRect.sizeDelta = ((RectTransform)template.transform).sizeDelta;

            Toggle toggle = row.GetComponent<Toggle>();

            var box = new GameObject("Background", typeof(RectTransform), typeof(Image));
            var boxRect = (RectTransform)box.transform;
            boxRect.SetParent(rowRect, false);
            boxRect.anchorMin = boxRect.anchorMax = new Vector2(0f, 0.5f);
            boxRect.pivot = new Vector2(0f, 0.5f);
            boxRect.anchoredPosition = new Vector2(4f, 0f);
            boxRect.sizeDelta = new Vector2(26f, 26f);

            Image background = box.GetComponent<Image>();
            background.color = new Color(1f, 1f, 1f, 0.25f);
            background.raycastTarget = true;

            var mark = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            var markRect = (RectTransform)mark.transform;
            markRect.SetParent(boxRect, false);
            markRect.anchorMin = Vector2.zero;
            markRect.anchorMax = Vector2.one;
            markRect.offsetMin = new Vector2(5f, 5f);
            markRect.offsetMax = new Vector2(-5f, -5f);

            Image checkmark = mark.GetComponent<Image>();
            checkmark.color = Color.white;
            checkmark.raycastTarget = false;
            checkmark.enabled = false;
            _reduceMotionMark = checkmark;

            var label = new GameObject("Label", typeof(RectTransform));
            var labelRect = (RectTransform)label.transform;
            labelRect.SetParent(rowRect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(40f, 0f);
            labelRect.offsetMax = Vector2.zero;

            TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 22f;
            text.alignment = TextAlignmentOptions.Left;
            text.raycastTarget = false;
            text.color = Color.white;
            text.text = "Reduce Motion";

            toggle.targetGraphic = background;
            toggle.isOn = false;
            return toggle;
        }
    }
}