using System.Collections.Generic;
using Agate.MVC.Base;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectTA.Module.GameFlow
{
    /// <summary>
    /// Scene view for the run. Owns the per-frame tick, the same way BulletPoolView does, and holds
    /// the statue transform the spawn ring is measured from. It also applies the run's time scale,
    /// because pausing and slow motion are a global engine setting and this is the run's own view.
    /// </summary>
    public class GameFlowView : BaseView
    {
        [SerializeField] private Transform _statue;
        [SerializeField] private Camera _camera;

        [Header("Time")]
        [SerializeField] private float _slowMotionScale = 0.25f;

        /// <summary>Engine scale held during a kill freeze: near zero, not zero, so physics keeps settling.</summary>
        [SerializeField] private float _hitStopScale = 0.05f;
        [SerializeField] private float _killHitStopSeconds = 0.06f;

        [Header("Spawn telegraph (GDD §7)")]
        /// <summary>Monsters appear outside the camera, so the border marker is the only warning there is.</summary>
        [SerializeField] private int _spawnWarningCount = 8;
        [SerializeField] private float _spawnWarningSeconds = 1.4f;
        [SerializeField] private float _spawnWarningFontSize = 26f;
        /// <summary>How far inside the border the marker sits, as a fraction of the viewport.</summary>
        [SerializeField] private float _spawnWarningInset = 0.06f;
        [SerializeField] private Color _spawnWarningColor = new Color(1f, 0.45f, 0.35f);

        [Header("Screen effects (URP)")]
        /// <summary>Vignette at full statue health and at zero. The gap is what reads as "in danger".</summary>
        [SerializeField] private float _vignetteCalm = 0.12f;
        [SerializeField] private float _vignetteDanger = 0.45f;
        /// <summary>Saturation offset at full and at zero statue health, in the post-process range.</summary>
        [SerializeField] private float _saturationCalm = 0f;
        [SerializeField] private float _saturationDanger = -35f;
        [SerializeField] private float _damagePulseSeconds = 0.35f;
        [SerializeField] private Color _damagePulseColor = new Color(1f, 0.35f, 0.35f);
        [SerializeField] private float _fxLerpPerSecond = 2.5f;

        private UnityAction<float> _onTick;
        private UnityAction _onPausePressed;

        private sealed class SpawnWarning
        {
            public TMP_Text Label;
            public Vector3 Position;
            public float Elapsed;
        }

        private readonly List<SpawnWarning> _spawnWarnings = new List<SpawnWarning>();
        private int _nextSpawnWarning;

        private Volume _volume;
        private Vignette _vignette;
        private ColorAdjustments _color;
        private float _statueThreat = 1f;
        private float _shownSaturation;
        private float _damagePulseRemaining;

        /// <summary>Everything slows to this while the skill upgrade interface is open.</summary>
        public float SlowMotionScale => _slowMotionScale;

        public float HitStopScale => _hitStopScale;

        public float KillHitStopSeconds => _killHitStopSeconds;

        public void SetPauseCallback(UnityAction onPausePressed)
        {
            _onPausePressed = onPausePressed;
        }

        /// <summary>Only GameFlow writes this — 0 pauses, SlowMotionScale slows, 1 is normal.</summary>
        public void SetTimeScale(float scale)
        {
            Time.timeScale = Mathf.Max(0f, scale);
        }

        /// <summary>Origin of the ring. Falls back to the world origin when nothing is wired yet.</summary>
        public Vector2 StatuePosition => _statue != null
            ? (Vector2)_statue.position
            : Vector2.zero;

        public Camera Camera => _camera != null ? _camera : Camera.main;

        public void SetCallback(UnityAction<float> onTick)
        {
            _onTick = onTick;
        }

        private void Awake()
        {
            EnsureSpawnWarnings();
            EnsureScreenEffects();
        }

        private void Update()
        {
            _onTick?.Invoke(Time.deltaTime);

            // Both feed off unscaled time: a telegraph must keep pulsing through a kill freeze.
            float unscaled = Time.unscaledDeltaTime;
            TickSpawnWarnings(unscaled);
            TickScreenEffects(unscaled);

            // ponytail: raw Escape read, the same way BuildView reads E/F — route it through
            // InputController once the input asset grows a Pause action.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                _onPausePressed?.Invoke();
            }
        }

        #region SPAWN TELEGRAPH

        /// <summary>
        /// Announces a spawn that happened off screen. The marker is pinned to the viewport border in the
        /// direction of the spawn, because the camera never shows the point itself.
        /// </summary>
        public void ShowSpawnWarning(Vector2 worldPosition)
        {
            if (_spawnWarnings.Count == 0)
            {
                return;
            }

            SpawnWarning warning = _spawnWarnings[_nextSpawnWarning];
            _nextSpawnWarning = (_nextSpawnWarning + 1) % _spawnWarnings.Count;

            warning.Position = ToBorderPosition(worldPosition);
            warning.Elapsed = 0f;
            warning.Label.gameObject.SetActive(true);
            PulseSpawnWarning(warning, 0f);
        }

        private Vector3 ToBorderPosition(Vector2 worldPosition)
        {
            Camera viewCamera = Camera;
            if (viewCamera == null)
            {
                return worldPosition;
            }

            Vector3 viewport = viewCamera.WorldToViewportPoint(
                new Vector3(worldPosition.x, worldPosition.y, 0f));
            Vector2 clamped = ScreenEdgeModel.ClampViewport(viewport, _spawnWarningInset);

            float depth = Mathf.Abs(viewCamera.transform.position.z);
            Vector3 placed = viewCamera.ViewportToWorldPoint(new Vector3(clamped.x, clamped.y, depth));

            // The marker is 2D art on the play plane, not a point at the camera's depth.
            return new Vector3(placed.x, placed.y, 0f);
        }

        private void TickSpawnWarnings(float deltaSeconds)
        {
            for (int i = 0; i < _spawnWarnings.Count; i++)
            {
                SpawnWarning warning = _spawnWarnings[i];
                if (warning.Elapsed >= _spawnWarningSeconds)
                {
                    continue;
                }

                warning.Elapsed += deltaSeconds;
                if (warning.Elapsed >= _spawnWarningSeconds)
                {
                    warning.Label.gameObject.SetActive(false);
                    continue;
                }

                PulseSpawnWarning(warning, warning.Elapsed / _spawnWarningSeconds);
            }
        }

        /// <summary>Blink and fade: a marker that holds steadily stops reading as "incoming".</summary>
        private void PulseSpawnWarning(SpawnWarning warning, float progress)
        {
            Color color = _spawnWarningColor;
            color.a = (1f - progress) * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(progress * Mathf.PI * 4f)));
            warning.Label.color = color;
            warning.Label.fontSize = _spawnWarningFontSize * (1f + 0.35f * (1f - progress));
            warning.Label.transform.position = warning.Position;
        }

        /// <summary>
        /// Markers built at runtime, the same stopgap BuildView uses for its interact prompt: the art pack
        /// has no warning glyph, and a prefab would need the Editor to write.
        /// </summary>
        private void EnsureSpawnWarnings()
        {
            if (_spawnWarnings.Count > 0 || _spawnWarningCount <= 0)
            {
                return;
            }

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null)
            {
                Debug.LogError("[GameFlow] No default TMP font asset: spawn warnings are off.");
                return;
            }

            for (int i = 0; i < _spawnWarningCount; i++)
            {
                var host = new GameObject("SpawnWarning");
                host.transform.SetParent(null);

                TextMeshPro label = host.AddComponent<TextMeshPro>();
                label.font = font;
                label.fontSize = _spawnWarningFontSize;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.sortingOrder = 60;
                label.text = "!";

                host.SetActive(false);
                _spawnWarnings.Add(new SpawnWarning { Label = label });
            }
        }

        #endregion

        #region SCREEN EFFECTS

        /// <summary>
        /// Statue health as a 0..1 ratio. Low health closes the vignette in and drains colour, which is the
        /// one cue the HUD bar cannot give while the player is fighting away from the statue.
        /// </summary>
        public void SetStatueThreat(float healthRatio)
        {
            _statueThreat = Mathf.Clamp01(healthRatio);
        }

        /// <summary>A hit on the statue throws a short red pulse on top of the health-driven grade.</summary>
        public void PulseDamage()
        {
            _damagePulseRemaining = _damagePulseSeconds;
        }

        public void ResetScreenEffects()
        {
            _statueThreat = 1f;
            _damagePulseRemaining = 0f;
        }

        private void TickScreenEffects(float deltaSeconds)
        {
            float danger = 1f - _statueThreat;
            float pulse = _damagePulseSeconds > 0f
                ? Mathf.Clamp01(_damagePulseRemaining / _damagePulseSeconds)
                : 0f;
            _damagePulseRemaining = Mathf.Max(0f, _damagePulseRemaining - deltaSeconds);

            float step = _fxLerpPerSecond * deltaSeconds;

            if (_vignette != null)
            {
                float target = Mathf.Lerp(_vignetteCalm, _vignetteDanger, danger) + 0.25f * pulse;
                var intensity = _vignette.intensity;
                intensity.Override(Mathf.MoveTowards(intensity.value, target, step * 0.5f));
            }

            if (_color != null)
            {
                _shownSaturation = Mathf.MoveTowards(
                    _shownSaturation,
                    Mathf.Lerp(_saturationCalm, _saturationDanger, danger),
                    step * 25f);

                var saturation = _color.saturation;
                saturation.Override(_shownSaturation);

                var filter = _color.colorFilter;
                Color target = Color.Lerp(Color.white, _damagePulseColor, pulse * 0.6f);
                filter.Override(Color.Lerp(filter.value, target, Mathf.Clamp01(step * 4f)));
            }
        }

        /// <summary>
        /// Global post-process volume built at runtime: the scene authors no Volume, and a profile asset
        /// would need the Editor to write one. Camera post-processing is switched on here too — URP ignores
        /// every volume on a camera that has it off.
        /// </summary>
        private void EnsureScreenEffects()
        {
            if (_volume != null)
            {
                return;
            }

            Camera viewCamera = Camera;
            if (viewCamera != null)
            {
                UniversalAdditionalCameraData data = viewCamera.GetUniversalAdditionalCameraData();
                if (data != null)
                {
                    data.renderPostProcessing = true;
                }
            }

            var host = new GameObject("ScreenEffects");
            host.transform.SetParent(null);

            _volume = host.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _vignette = profile.Add<Vignette>(true);
            _vignette.smoothness.Override(0.6f);
            _vignette.intensity.Override(_vignetteCalm);

            _color = profile.Add<ColorAdjustments>(true);
            _shownSaturation = _saturationCalm;
            _color.saturation.Override(_saturationCalm);
            _color.colorFilter.Override(Color.white);

            _volume.profile = profile;
        }

        #endregion

        /// <summary>Fallback half-view when no camera is wired, fed from MonsterConstants by the controller.</summary>
        private float _fallbackHalfViewSize = 250f;

        public void SetSpawnDistance(float cameraSpawnDistance)
        {
            _fallbackHalfViewSize = cameraSpawnDistance * 0.5f;
        }

        /// <summary>Half extents of what the camera sees, used by the pre-wall spawn fallback.</summary>
        public void GetHalfViewSize(out float halfWidth, out float halfHeight)
        {
            Camera camera = Camera;
            if (camera == null)
            {
                halfWidth = _fallbackHalfViewSize;
                halfHeight = halfWidth;
                return;
            }

            halfHeight = camera.orthographicSize;
            halfWidth = halfHeight * camera.aspect;
        }
    }
}
