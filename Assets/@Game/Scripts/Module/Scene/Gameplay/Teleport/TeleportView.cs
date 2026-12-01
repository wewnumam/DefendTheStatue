using System.Collections.Generic;
using Agate.MVC.Base;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace ProjectTA.Module.Teleport
{
    /// <summary>
    /// Draws the three pods and reads the interaction key. A pod is dim until it is built. The view owns
    /// no rules: it reports "the player pressed E next to pod N" and the controller decides.
    /// </summary>
    public class TeleportView : BaseView
    {
        /// <summary>Optional: with no prefab wired the pods stay invisible but the logic still runs.</summary>
        [SerializeField] private SpriteRenderer _podPrefab;
        [SerializeField] private Camera _camera;
        [SerializeField] private Color _unbuiltColor = new Color(0.5f, 0.5f, 0.6f, 0.7f);
        [SerializeField] private Color _builtColor = new Color(0.35f, 0.85f, 0.95f);
        [SerializeField] private Color _selectedColor = new Color(1f, 0.85f, 0.3f);

        private readonly Dictionary<int, SpriteRenderer> _pods = new Dictionary<int, SpriteRenderer>();
        private UnityAction<float> _onTick;
        private float _interactRadius = 24f;

        /// <summary>
        /// The pod art is authored one unit wide, while the statue is 50 and a monster 25. Unscaled it
        /// was a speck nobody could see or click, so every pod is scaled to this world width.
        /// </summary>
        private const float PodWorldSize = 24f;

        public void SetCallback(UnityAction<float> onTick)
        {
            _onTick = onTick;
        }

        public void SetInteractRadius(float radius)
        {
            _interactRadius = radius;
        }

        public void SpawnPods(IReadOnlyList<TeleportPodState> pods)
        {
            ClearPods();

            if (_podPrefab == null)
            {
                return;
            }

            for (int i = 0; i < pods.Count; i++)
            {
                SpriteRenderer pod = Instantiate(_podPrefab, transform);
                pod.transform.localPosition = new Vector3(pods[i].Position.x, pods[i].Position.y, 0f);
                pod.color = _unbuiltColor;

                float spriteWidth = pod.sprite != null ? pod.sprite.bounds.size.x : 0f;
                if (spriteWidth > 0.0001f)
                {
                    pod.transform.localScale = Vector3.one * (PodWorldSize / spriteWidth);
                }

                _pods[pods[i].Index] = pod;
            }
        }

        public void SetBuilt(int index, bool built)
        {
            if (_pods.TryGetValue(index, out SpriteRenderer pod) && pod != null)
            {
                pod.color = built ? _builtColor : _unbuiltColor;
            }
        }

        public void SetSelected(int index, bool selected)
        {
            if (_pods.TryGetValue(index, out SpriteRenderer pod) && pod != null)
            {
                pod.color = selected ? _selectedColor : _builtColor;
            }
        }

        public void ClearPods()
        {
            foreach (SpriteRenderer pod in _pods.Values)
            {
                if (pod != null)
                {
                    Destroy(pod.gameObject);
                }
            }

            _pods.Clear();
        }

        /// <summary>Index of the closest pod inside the interaction radius, or -1.</summary>
        public int FindPodNear(Vector2 position, IReadOnlyList<TeleportPodState> pods)
        {
            int best = -1;
            float bestSquared = _interactRadius * _interactRadius;

            for (int i = 0; i < pods.Count; i++)
            {
                float squared = (pods[i].Position - position).sqrMagnitude;
                if (squared <= bestSquared)
                {
                    bestSquared = squared;
                    best = pods[i].Index;
                }
            }

            return best;
        }

        public bool InteractPressed =>
            Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

        public bool CancelPressed =>
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        /// <summary>GDD §11: the pods are clicked, not only keyed. Returns the pod under the cursor.</summary>
        public int FindClickedPod(IReadOnlyList<TeleportPodState> pods)
        {
            Mouse mouse = Mouse.current;
            Camera camera = _camera != null ? _camera : Camera.main;
            if (mouse == null || camera == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return -1;
            }

            Vector2 screen = mouse.position.ReadValue();
            Vector2 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));
            int best = -1;
            float bestSquared = _interactRadius * _interactRadius * 2.25f;

            for (int i = 0; i < pods.Count; i++)
            {
                float squared = (pods[i].Position - world).sqrMagnitude;
                if (squared <= bestSquared)
                {
                    bestSquared = squared;
                    best = pods[i].Index;
                }
            }

            return best;
        }

        private void Update()
        {
            _onTick?.Invoke(Time.deltaTime);
        }
    }
}
