using Agate.MVC.Base;
using ProjectTA.Module.GameConstants;
using ProjectTA.Module.Statue;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectTA.Module.GameStateUi
{
    /// <summary>
    /// Owns the five game state screens. Every panel is authored in the scene and wired here; the
    /// view only toggles them. PreGame, GameOver and GameWin are exclusive, while pause and the skill
    /// upgrade overlay can sit on top of a running match.
    /// </summary>
    public class GameStateUiView : BaseView
    {
        [Header("Screens")]
        [SerializeField] private GameObject _preGamePanel;
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private GameObject _upgradeSkillPanel;
        [SerializeField] private GameObject _gameOverPanel;
        [SerializeField] private GameObject _gameWinPanel;

        private UnityAction _onRestart;
        private TMP_Text _gameOverStats;
        private TMP_Text _gameWinStats;

        private UnityAction _onUpgradeStatue;
        private UnityAction _onCloseUpgradePanel;
        private TMP_Text _upgradeBody;

        /// <summary>GDD §15: hold WASD four seconds to close the statue panel, with live feedback.</summary>
        private const float AutoCloseHoldSeconds = 4f;
        private const float AutoCloseMinOpenSeconds = 0.25f;
        private Image _holdFill;
        private TMP_Text _holdWarning;
        private float _holdSeconds;
        private float _panelOpenedAt;
        private bool _closingFromHold;

        [Header("Upgrade Overlay")]
        /// <summary>Authored in the scene; the view never builds this button at runtime.</summary>
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private TMP_Text _upgradeButtonLabel;

        public void SetRestartCallback(UnityAction onRestart)
        {
            _onRestart = onRestart;
        }

        /// <summary>
        /// GDD §15: the upgrade overlay wires its authored button here; the body text is still built
        /// once because the scene ships only the panel background.
        /// </summary>
        public void SetUpgradeCallbacks(UnityAction onUpgradeStatue, UnityAction onCloseUpgradePanel)
        {
            _onUpgradeStatue = onUpgradeStatue;
            _onCloseUpgradePanel = onCloseUpgradePanel;

            if (_upgradeButton != null)
            {
                _upgradeButton.onClick.AddListener(() => _onUpgradeStatue?.Invoke());
            }
        }

        /// <summary>
        /// Fills the overlay with the eight skill rows, the statue upgrade price, and the next level's
        /// gates with live progress (GDD §5).
        /// </summary>
        public void ShowUpgradePanel(
            PlayerSkillConstants skills,
            int statueLevel,
            int essence,
            int nextLevel,
            bool gateReady,
            string[] gateLines)
        {
            EnsureUpgradeContent();
            if (_upgradeBody == null)
            {
                return;
            }

            string body = skills != null
                ? string.Join("\n", skills.BuildSkillLines())
                : string.Empty;

            if (gateLines != null && gateLines.Length > 0)
            {
                body += "\n\nUpgrade to level " + nextLevel + ":";
                for (int i = 0; i < gateLines.Length; i++)
                {
                    body += "\n" + gateLines[i];
                }

                if (!gateReady)
                {
                    body += "\n(requirements not met)";
                }
            }

            _upgradeBody.text = body;

            bool maxed = statueLevel >= StatueModel.MaxLevel;
            int cost = StatueModel.GetUpgradeCost(statueLevel);

            if (_upgradeButtonLabel != null)
            {
                _upgradeButtonLabel.text = maxed
                    ? "Statue MAX"
                    : gateReady
                        ? $"Upgrade Statue — {cost} essence"
                        : $"Upgrade Statue — {cost} essence (locked)";
            }

            if (_upgradeButton != null)
            {
                _upgradeButton.interactable = !maxed && gateReady && essence >= cost;
            }
        }

        /// <summary>Scene button hook: both results panels route their Restart button here.</summary>
        public void RestartRequested()
        {
            _onRestart?.Invoke();
        }

        /// <summary>Fills both results panels; only the active one is visible.</summary>
        public void ShowResults(RunStats stats)
        {
            _gameOverStats = EnsureStats(_gameOverPanel, _gameOverStats);
            _gameWinStats = EnsureStats(_gameWinPanel, _gameWinStats);

            string text = stats.Format();
            if (_gameOverStats != null)
            {
                _gameOverStats.text = text;
            }

            if (_gameWinStats != null)
            {
                _gameWinStats.text = text;
            }
        }

        private void Awake()
        {
            HideAll();
        }

        public void HideAll()
        {
            SetActive(_preGamePanel, false);
            SetActive(_pausePanel, false);
            SetActive(_upgradeSkillPanel, false);
            SetActive(_gameOverPanel, false);
            SetActive(_gameWinPanel, false);
        }

        public void ShowPreGame()
        {
            HideAll();
            SetActive(_preGamePanel, true);
        }

        public void ShowGameOver()
        {
            HideAll();
            SetActive(_gameOverPanel, true);
        }

        public void ShowGameWin()
        {
            HideAll();
            SetActive(_gameWinPanel, true);
        }

        /// <summary>Overlay on a running match, so it never hides the other screens.</summary>
        public void SetPause(bool isPaused)
        {
            SetActive(_pausePanel, isPaused);
        }

        /// <summary>Overlay on a running match: the upgrade interface dims the game, it does not replace it.</summary>
        public void SetUpgradeSkill(bool isOpen)
        {
            SetActive(_upgradeSkillPanel, isOpen);
            _holdSeconds = 0f;
            _closingFromHold = false;

            if (!isOpen)
            {
                return;
            }

            _panelOpenedAt = Time.unscaledTime;
            EnsureHoldUi();
            UpdateHoldUi();
        }

        /// <summary>
        /// GDD §15: WASD held for four seconds closes the panel; the bar fills and the last two
        /// seconds warn. A click or scroll closes it immediately. Unscaled time, so
        /// the 0.15x panel slow motion cannot stretch the wait.
        /// </summary>
        private void Update()
        {
            if (_upgradeSkillPanel == null || !_upgradeSkillPanel.activeSelf || _closingFromHold)
            {
                return;
            }

            float delta = Time.unscaledDeltaTime;
            if (WasdHeld())
            {
                _holdSeconds += delta;
            }
            else
            {
                _holdSeconds = 0f;
            }

            UpdateHoldUi();

            if (_holdSeconds >= AutoCloseHoldSeconds)
            {
                CloseFromHold();
                return;
            }

            if (Time.unscaledTime - _panelOpenedAt < AutoCloseMinOpenSeconds)
            {
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            bool clicked = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            bool scrolled = Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f;
            if ((clicked || scrolled) && !PointerOverButton())
            {
                CloseFromHold();
            }
        }

        private static readonly System.Collections.Generic.List<RaycastResult> UiHits =
            new System.Collections.Generic.List<RaycastResult>();

        /// <summary>
        /// A click that lands on a Button is an action, not a dismissal. Closing on the press frame
        /// deactivates the panel before the button's release-time onClick runs, which is why clicking
        /// Upgrade Statue only ever closed the panel.
        /// </summary>
        private static bool PointerOverButton()
        {
            EventSystem events = EventSystem.current;
            Mouse mouse = Mouse.current;
            if (events == null || mouse == null)
            {
                return false;
            }

            var data = new PointerEventData(events) { position = mouse.position.ReadValue() };
            UiHits.Clear();
            events.RaycastAll(data, UiHits);

            for (int i = 0; i < UiHits.Count; i++)
            {
                if (UiHits[i].gameObject.GetComponentInParent<Button>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void CloseFromHold()
        {
            _closingFromHold = true;
            _holdSeconds = 0f;
            UpdateHoldUi();
            _onCloseUpgradePanel?.Invoke();
        }

        private static bool WasdHeld()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return false;
            }

            return keyboard.wKey.isPressed || keyboard.aKey.isPressed
                || keyboard.sKey.isPressed || keyboard.dKey.isPressed;
        }

        /// <summary>One bar and one label, built lazily under the authored panel.</summary>
        private void EnsureHoldUi()
        {
            if (_holdFill != null || _upgradeSkillPanel == null)
            {
                return;
            }

            var back = new GameObject("HoldBack", typeof(RectTransform));
            RectTransform backRect = back.GetComponent<RectTransform>();
            backRect.SetParent(_upgradeSkillPanel.transform, false);
            backRect.anchorMin = backRect.anchorMax = new Vector2(0.5f, 0f);
            backRect.pivot = new Vector2(0.5f, 0f);
            backRect.anchoredPosition = new Vector2(0f, 24f);
            backRect.sizeDelta = new Vector2(360f, 14f);
            Image backImage = back.AddComponent<Image>();
            backImage.color = new Color(0f, 0f, 0f, 0.6f);
            backImage.raycastTarget = false;

            var fill = new GameObject("HoldFill", typeof(RectTransform));
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.SetParent(back.transform, false);
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = new Vector2(0f, 0f);
            _holdFill = fill.AddComponent<Image>();
            _holdFill.color = new Color(0.95f, 0.8f, 0.25f, 0.95f);
            _holdFill.raycastTarget = false;

            _holdWarning = CreatePanelText(
                "HoldWarning", _upgradeSkillPanel.transform, new Vector2(0.5f, 0f),
                new Vector2(0f, 44f), new Vector2(360f, 24f), TextAlignmentOptions.Center);
            _holdWarning.fontSize = 16f;
        }

        private void UpdateHoldUi()
        {
            if (_holdFill == null)
            {
                return;
            }

            float progress = Mathf.Clamp01(_holdSeconds / AutoCloseHoldSeconds);
            RectTransform fillRect = _holdFill.rectTransform;
            fillRect.sizeDelta = new Vector2(360f * progress, 0f);

            if (_holdWarning == null)
            {
                return;
            }

            if (_holdSeconds >= 3f)
            {
                _holdWarning.text = "Closing in 1...";
            }
            else if (_holdSeconds >= 2f)
            {
                _holdWarning.text = "Closing in 2...";
            }
            else
            {
                _holdWarning.text = _holdSeconds > 0f ? "Hold WASD to close" : string.Empty;
            }
        }

        /// <summary>Runtime text under a results panel; created once, reused on every run.</summary>
        private static TMP_Text EnsureStats(GameObject panel, TMP_Text existing)
        {
            if (panel == null)
            {
                return existing;
            }

            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject("ResultsStats", typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(panel.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, -150f);
            rect.sizeDelta = new Vector2(620f, 260f);

            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 22f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// Builds the overlay body once and re-routes the authored close button: the scene's button
        /// hides the panel directly, which would leave the slow motion on.
        /// </summary>
        private void EnsureUpgradeContent()
        {
            if (_upgradeBody != null || _upgradeSkillPanel == null)
            {
                return;
            }

            Transform close = _upgradeSkillPanel.transform.Find("CloseButton");
            if (close != null && close.TryGetComponent(out Button closeButton))
            {
                closeButton.onClick.AddListener(() => _onCloseUpgradePanel?.Invoke());
            }

            _upgradeBody = CreatePanelText(
                "UpgradeBody", _upgradeSkillPanel.transform, new Vector2(0f, 1f), new Vector2(20f, -110f),
                new Vector2(472f, 340f), TextAlignmentOptions.TopLeft);
            _upgradeBody.rectTransform.pivot = new Vector2(0f, 1f);
        }

        private static TMP_Text CreatePanelText(
            string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 15f;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static void SetActive(GameObject panel, bool isActive)
        {
            if (panel != null && panel.activeSelf != isActive)
            {
                panel.SetActive(isActive);
            }
        }
    }
}
