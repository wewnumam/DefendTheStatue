using System.Collections.Generic;
using Agate.MVC.Base;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace ProjectTA.Module.Monster
{
    /// <summary>
    /// Scene view for the monster pool. It also owns the per-frame tick, the same way BulletPoolView
    /// does, so the model is advanced once per rendered frame. Hit numbers ride on top of it.
    /// </summary>
    public class MonsterPoolView : BaseView
    {
        [SerializeField] private GameObject _monsterPrefab;
        [SerializeField] private Camera _camera;

        [Header("Damage numbers")]
        /// <summary>Enough labels for one wave landing at once; nothing is allocated at hit time.</summary>
        [SerializeField] private int _damageNumberCount = 20;
        [SerializeField] private float _damageNumberSeconds = 0.55f;

        /// <summary>World units over one lifetime. A monster is 25 units tall, so the drift must read.</summary>
        [SerializeField] private float _damageNumberRise = 4f;
        [SerializeField] private float _damageNumberFontSize = 12f;
        [SerializeField] private Color _damageColor = new Color(1f, 0.9f, 0.55f);
        [SerializeField] private Color _killColor = new Color(1f, 0.5f, 0.35f);

        private UnityAction<float> _onTick;

        private sealed class DamageNumber
        {
            public TMP_Text Text;
            public Vector3 Origin;
            public float Elapsed;
        }

        private readonly List<DamageNumber> _damageNumbers = new List<DamageNumber>();
        private int _nextDamageNumber;
        private bool _reduceMotion;

        public GameObject MonsterPrefab => _monsterPrefab;

        public Camera Camera => _camera;

        public void SetCallback(UnityAction<float> onTick)
        {
            _onTick = onTick;
        }

        private void Awake()
        {
            EnsureDamageNumbers();
        }

        private void Update()
        {
            _onTick?.Invoke(Time.deltaTime);

            // Unscaled, so a number keeps rising through the kill freeze it was born in.
            TickDamageNumbers(Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Hit number over a monster. Called once per hit by the pool, so it never allocates: a label is
        /// rented round-robin and the oldest number is overwritten when a whole wave lands together.
        /// </summary>
        public void ShowDamage(Vector2 worldPosition, float amount, bool isKill)
        {
            int value = Mathf.RoundToInt(amount);
            if (value <= 0 || _damageNumbers.Count == 0)
            {
                return;
            }

            DamageNumber number = _damageNumbers[_nextDamageNumber];
            _nextDamageNumber = (_nextDamageNumber + 1) % _damageNumbers.Count;

            number.Text.text = value.ToString();
            number.Text.color = isKill ? _killColor : _damageColor;
            number.Text.fontSize = isKill ? _damageNumberFontSize * 1.35f : _damageNumberFontSize;
            number.Origin = worldPosition;
            number.Elapsed = 0f;
            number.Text.gameObject.SetActive(true);
            MoveDamageNumber(number, 0f);
        }

        private void TickDamageNumbers(float deltaSeconds)
        {
            for (int i = 0; i < _damageNumbers.Count; i++)
            {
                DamageNumber number = _damageNumbers[i];
                if (number.Elapsed >= _damageNumberSeconds)
                {
                    continue;
                }

                number.Elapsed += deltaSeconds;

                if (number.Elapsed >= _damageNumberSeconds)
                {
                    number.Text.gameObject.SetActive(false);
                    continue;
                }

                MoveDamageNumber(number, number.Elapsed / _damageNumberSeconds);
            }
        }

        /// <summary>
        /// GDD §15 accessibility: with reduced motion the number fades where it landed instead of drifting.
        /// </summary>
        public void SetReduceMotion(bool reduceMotion)
        {
            _reduceMotion = reduceMotion;
        }

        /// <summary>Rise and fade. The label is world-anchored, so no parent moves or scales it.</summary>
        private void MoveDamageNumber(DamageNumber number, float progress)
        {
            float rise = _reduceMotion ? 0f : _damageNumberRise * progress;
            number.Text.transform.position = number.Origin + Vector3.up * rise;

            Color color = number.Text.color;
            color.a = 1f - progress * progress;
            number.Text.color = color;
        }

        /// <summary>
        /// World-space TextMeshPro labels built at runtime, the same stopgap BuildView uses for its
        /// interact prompt: an authored prefab is the upgrade path, but the only wiring it would add is
        /// the default font and a sorting order, which these two lines set anyway.
        /// </summary>
        private void EnsureDamageNumbers()
        {
            if (_damageNumbers.Count > 0 || _damageNumberCount <= 0)
            {
                return;
            }

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null)
            {
                Debug.LogError("[MonsterPool] No default TMP font asset: damage numbers are off.");
                return;
            }

            for (int i = 0; i < _damageNumberCount; i++)
            {
                var host = new GameObject("DamageNumber");
                // World-anchored: no pool parent, so neither the arena nor its scale can drag the label.
                host.transform.SetParent(null);

                TextMeshPro label = host.AddComponent<TextMeshPro>();
                label.font = font;
                label.fontSize = _damageNumberFontSize;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.sortingOrder = 30;
                label.text = "0";

                host.SetActive(false);
                _damageNumbers.Add(new DamageNumber { Text = label });
            }
        }
    }
}
