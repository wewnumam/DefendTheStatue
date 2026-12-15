using System.Collections.Generic;
using Agate.MVC.Base;
using UnityEngine;
using UnityEngine.Events;

namespace ProjectTA.Module.Tower
{
    /// <summary>
    /// One tower sprite per built tower, its transparent attack-range disc, and the fireballs in
    /// flight. Damage is still applied the moment the tower fires (GDD §9 gives the shot no travel
    /// time), so a fireball is feedback only: it homes on the body it was fired at, which makes a
    /// walking monster read as tracked instead of growing a laser beam.
    /// </summary>
    public class TowerView : BaseView
    {
        [SerializeField] private SpriteRenderer _towerPrefab;
        [SerializeField] private SpriteRenderer _projectilePrefab;
        [SerializeField] private SpriteRenderer _rangePrefab;
        [SerializeField] private float _projectileSpeed = 60f;
        [SerializeField] private float _projectileSize = 1.5f;
        [SerializeField] private float _projectileSeconds = 2f;

        /// <summary>One shot in flight. The id lets the view re-aim at the live body every frame.</summary>
        private sealed class Projectile
        {
            public SpriteRenderer Renderer;
            public int TargetId;
            public Vector2 Direction;
            public float Remaining;
        }

        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly Dictionary<int, SpriteRenderer> _towerObjects = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, SpriteRenderer> _rangeObjects = new Dictionary<int, SpriteRenderer>();

        /// <summary>Live monster positions; the controller owns the dictionary and refills it per tick.</summary>
        private IReadOnlyDictionary<int, Vector2> _targets;

        private UnityAction<float> _onTick;

        public void SetCallback(UnityAction<float> onTick)
        {
            _onTick = onTick;
        }

        public void SetTargets(IReadOnlyDictionary<int, Vector2> targets)
        {
            _targets = targets;
        }

        public void AddTower(Vector2 position, float size)
        {
            AddTower(-1, -1, position, size, 0f);
        }

        /// <summary>Slot-keyed so a destroyed tower removes exactly its own body, not a sibling.</summary>
        public void AddTower(int territoryIndex, int cornerIndex, Vector2 position, float size, float range)
        {
            if (_towerPrefab == null)
            {
                return;
            }

            int key = SlotKey(territoryIndex, cornerIndex);

            SpriteRenderer disc = AddRangeDisc(key, position, range);
            if (disc != null)
            {
                // Created before the body so it renders underneath it.
                disc.sortingOrder = -1;
            }

            SpriteRenderer tower = Instantiate(_towerPrefab, transform);
            tower.transform.localPosition = new Vector3(position.x, position.y, 0f);
            tower.transform.localScale = new Vector3(size, size, 1f);
            _towerObjects[key] = tower;
        }

        private SpriteRenderer AddRangeDisc(int key, Vector2 position, float range)
        {
            if (_rangePrefab == null || range <= 0f)
            {
                return null;
            }

            SpriteRenderer disc = Instantiate(_rangePrefab, transform);
            disc.transform.localPosition = new Vector3(position.x, position.y, 0f);

            // The disc art is authored at its own size, so scale it to the range it has to show.
            float nativeWidth = disc.sprite != null ? Mathf.Max(0.0001f, disc.sprite.bounds.size.x) : 1f;
            disc.transform.localScale = Vector3.one * (range * 2f / nativeWidth);

            _rangeObjects[key] = disc;
            return disc;
        }

        public void RemoveTower(int territoryIndex, int cornerIndex)
        {
            int key = SlotKey(territoryIndex, cornerIndex);
            DestroySlot(_towerObjects, key);
            DestroySlot(_rangeObjects, key);
        }

        private static void DestroySlot(Dictionary<int, SpriteRenderer> slots, int key)
        {
            if (!slots.TryGetValue(key, out SpriteRenderer renderer))
            {
                return;
            }

            if (renderer != null)
            {
                Destroy(renderer.gameObject);
            }

            slots.Remove(key);
        }

        private static int SlotKey(int territoryIndex, int cornerIndex)
        {
            return territoryIndex * 100 + cornerIndex;
        }

        /// <summary>Spawns the fireball that chases <paramref name="monsterId"/>; the hit already landed.</summary>
        public void ShowShot(Vector2 from, int monsterId, Vector2 to)
        {
            if (_projectilePrefab == null)
            {
                return;
            }

            SpriteRenderer fireball = Instantiate(_projectilePrefab, transform);
            fireball.transform.localPosition = new Vector3(from.x, from.y, 0f);

            // _projectileSize is the fireball's world diameter; the art has its own.
            float nativeWidth = fireball.sprite != null ? Mathf.Max(0.0001f, fireball.sprite.bounds.size.x) : 1f;
            fireball.transform.localScale = Vector3.one * (_projectileSize / nativeWidth);

            Vector2 delta = to - from;
            _projectiles.Add(new Projectile
            {
                Renderer = fireball,
                TargetId = monsterId,
                Direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right,
                Remaining = _projectileSeconds
            });
        }

        public void ClearTowers()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            _projectiles.Clear();
            _towerObjects.Clear();
            _rangeObjects.Clear();
        }

        private void Update()
        {
            _onTick?.Invoke(Time.deltaTime);
            MoveProjectiles(Time.deltaTime);
        }

        private void MoveProjectiles(float deltaTime)
        {
            float step = _projectileSpeed * deltaTime;

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _projectiles[i];
                projectile.Remaining -= deltaTime;

                if (projectile.Renderer == null || projectile.Remaining <= 0f)
                {
                    Despawn(i);
                    continue;
                }

                Vector2 position = projectile.Renderer.transform.localPosition;
                Vector2 target = position + projectile.Direction;
                if (_targets != null && _targets.TryGetValue(projectile.TargetId, out Vector2 live))
                {
                    target = live;
                }

                Vector2 delta = target - position;
                if (delta.magnitude <= step)
                {
                    Despawn(i);
                    continue;
                }

                projectile.Direction = delta.normalized;
                projectile.Renderer.transform.localPosition = position + projectile.Direction * step;
            }
        }

        private void Despawn(int index)
        {
            Projectile projectile = _projectiles[index];
            if (projectile.Renderer != null)
            {
                Destroy(projectile.Renderer.gameObject);
            }

            _projectiles.RemoveAt(index);
        }
    }
}
