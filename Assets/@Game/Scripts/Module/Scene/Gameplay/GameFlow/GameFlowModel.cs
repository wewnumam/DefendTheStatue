using Agate.MVC.Base;
using ProjectTA.Module.Build;
using ProjectTA.Utility;
using UnityEngine;

namespace ProjectTA.Module.GameFlow
{
    /// <summary>
    /// Run clock, spawn cadence, kill tally and the run's outcome. The boss arrives once at ten
    /// minutes; defeat lands when the statue or the player dies, victory when the boss dies.
    /// </summary>
    public class GameFlowModel : BaseModel
    {
        /// <summary>Reference game: the boss arrives at the ten-minute mark.</summary>
        public const float BossTriggerSeconds = 600f;

        public float GameSeconds { get; private set; }
        public int MonstersKilled { get; private set; }
        public int TreesChopped { get; private set; }
        public bool IsDefeat { get; private set; }
        public bool IsVictory { get; private set; }
        public bool HasBossSpawned { get; private set; }

        public bool IsRunOver => IsDefeat || IsVictory;

        /// <summary>Balance pass 2: spawn from the per-phase quota instead of the reference cadence.</summary>
        public bool UseQuotaSpawner { get; private set; }

        private float _spawnAccumulator;

        private readonly System.Collections.Generic.List<Utility.EnumManager.MonsterKind> _plan =
            new System.Collections.Generic.List<Utility.EnumManager.MonsterKind>();

        private readonly System.Collections.Generic.Queue<Utility.EnumManager.MonsterKind> _due =
            new System.Collections.Generic.Queue<Utility.EnumManager.MonsterKind>();

        /// <summary>Quota monsters held back because their target role is not on the field yet.</summary>
        private readonly System.Collections.Generic.List<Utility.EnumManager.MonsterKind> _deferred =
            new System.Collections.Generic.List<Utility.EnumManager.MonsterKind>();

        private int _planPhase = -1;
        private int _planSpawned;

        /// <summary>GDD §14: turtle play speeds the spawn clock; zero on a fresh run.</summary>
        public float TurtleScore { get; private set; }

        /// <summary>GDD §14: guard-led play weights the spawn mix towards Deasor.</summary>
        public float GuardScore { get; private set; }

        /// <summary>ASA verdict from the last thirty-second window. Balanced keeps the FSA phase mix.</summary>
        public Module.AdaptiveAi.AdaptiveProfile Profile { get; private set; }

        /// <summary>ASA: 1 normal, lower while the player is struggling, so fewer monsters show up.</summary>
        public float SpawnRateMultiplier { get; private set; } = 1f;

        public void SetAdaptiveScores(float turtleScore, float guardScore)
        {
            TurtleScore = Mathf.Clamp01(turtleScore);
            GuardScore = Mathf.Clamp01(guardScore);
            SetDataAsDirty();
        }

        /// <summary>The adaptive window's answer for the next thirty seconds of spawns.</summary>
        public void SetAdaptiveProfile(Module.AdaptiveAi.AdaptiveProfile profile, float spawnRateMultiplier)
        {
            Profile = profile;
            SpawnRateMultiplier = Mathf.Clamp(spawnRateMultiplier, 0.1f, 1f);
            SetDataAsDirty();
        }

        /// <summary>Reference game: max(40, 180 - minutes * 14) frames, so cadence speeds up over time.</summary>
        public float CurrentSpawnIntervalSeconds =>
            GameTime.FramesToSeconds(BuildRules.GetSpawnIntervalFrames(GameSeconds))
            * (1f - 0.4f * TurtleScore)
            / SpawnRateMultiplier;

        /// <summary>Balance pass 2 toggle, read once from the GameConstants asset.</summary>
        public void SetQuotaSpawner(bool enabled)
        {
            UseQuotaSpawner = enabled;
            ClearPlan();
        }

        private void ClearPlan()
        {
            _plan.Clear();
            _due.Clear();
            _deferred.Clear();
            _planPhase = -1;
            _planSpawned = 0;
        }

        public void Reset()
        {
            GameSeconds = 0f;
            MonstersKilled = 0;
            TreesChopped = 0;
            IsDefeat = false;
            IsVictory = false;
            HasBossSpawned = false;
            _spawnAccumulator = 0f;
            ClearPlan();
            TurtleScore = 0f;
            GuardScore = 0f;
            Profile = Module.AdaptiveAi.AdaptiveProfile.Balanced;
            SpawnRateMultiplier = 1f;
            SetDataAsDirty();
        }

        /// <summary>
        /// Advances the clock and reports how many monsters are due this frame. More than one is
        /// possible after a hitch or a long pause, so the caller spawns them all.
        /// </summary>
        public int Advance(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || IsDefeat || IsVictory)
            {
                return 0;
            }

            if (UseQuotaSpawner)
            {
                return AdvanceQuota(deltaSeconds);
            }

            GameSeconds += deltaSeconds;
            _spawnAccumulator += deltaSeconds;

            int spawns = 0;
            float interval = CurrentSpawnIntervalSeconds;
            while (interval > 0f && _spawnAccumulator >= interval)
            {
                _spawnAccumulator -= interval;
                spawns++;
            }

            if (spawns > 0)
            {
                SetDataAsDirty();
            }

            return spawns;
        }

        /// <summary>
        /// Quota mode: the clock advances as usual and the phase's plan releases evenly across its
        /// window (37 over four minutes, 130 over the boss phase's two). Returns how many are due.
        /// </summary>
        private int AdvanceQuota(float deltaSeconds)
        {
            GameSeconds += deltaSeconds;

            int phase = SpawnQuota.PhaseIndex(GameSeconds);
            int spawns = 0;

            if (phase != _planPhase)
            {
                // A phase boundary never eats the tail of the previous quota.
                while (_planSpawned < _plan.Count)
                {
                    _due.Enqueue(_plan[_planSpawned]);
                    _planSpawned++;
                    spawns++;
                }

                SpawnQuota.BuildPlan(phase, TurtleScore, GuardScore, _plan);
                _planPhase = phase;
                _planSpawned = 0;
            }

            float start = SpawnQuota.PhaseStartSeconds(phase);
            float duration = SpawnQuota.PhaseDurationSeconds(phase);
            float elapsed = Mathf.Min(GameSeconds, start + duration) - start;
            float pace = _plan.Count / duration;
            int target = Mathf.Clamp(Mathf.FloorToInt(elapsed * pace), 0, _plan.Count);

            while (_planSpawned < target)
            {
                _due.Enqueue(_plan[_planSpawned]);
                _planSpawned++;
                spawns++;
            }

            if (spawns > 0)
            {
                SetDataAsDirty();
            }

            return spawns;
        }

        /// <summary>
        /// Next quota monster. Deferred ones come first, but only when <paramref name="isAllowed"/>
        /// accepts them: a spawn held for a missing target must never block the roles that can walk
        /// in now. False when the phase has nothing left to hand out.
        /// </summary>
        public bool TryTakeSpawn(System.Func<Utility.EnumManager.MonsterKind, bool> isAllowed, out Utility.EnumManager.MonsterKind kind)
        {
            kind = Utility.EnumManager.MonsterKind.Stacker;
            if (isAllowed == null)
            {
                return false;
            }

            for (int i = 0; i < _deferred.Count; i++)
            {
                if (!isAllowed(_deferred[i]))
                {
                    continue;
                }

                kind = _deferred[i];
                _deferred.RemoveAt(i);
                return true;
            }

            if (_due.Count > 0)
            {
                kind = _due.Dequeue();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Next quota monster, deferred ones first. False when the phase has nothing left to hand out.
        /// The caller puts a monster back with <see cref="RequeueSpawn"/> when the target is missing.
        /// </summary>
        public bool TryTakeSpawn(out Utility.EnumManager.MonsterKind kind)
        {
            if (_deferred.Count > 0)
            {
                kind = _deferred[0];
                _deferred.RemoveAt(0);
                return true;
            }

            if (_due.Count > 0)
            {
                kind = _due.Dequeue();
                return true;
            }

            kind = Utility.EnumManager.MonsterKind.Stacker;
            return false;
        }

        /// <summary>Answer to the "wait until the target exists" rule: hold the spawn, do not drop it.</summary>
        public void RequeueSpawn(Utility.EnumManager.MonsterKind kind)
        {
            _deferred.Add(kind);
        }

        public void RegisterMonsterKilled(int essenceValue)
        {
            MonstersKilled++;
            SetDataAsDirty();
        }

        public void RegisterTreeChopped()
        {
            TreesChopped++;
            SetDataAsDirty();
        }

        public void MarkDefeat()
        {
            if (IsDefeat)
            {
                return;
            }

            IsDefeat = true;
            SetDataAsDirty();
        }

        /// <summary>Returns true only on the frame a health pool hits zero.</summary>
        public bool MarkDefeatIfDead(float health)
        {
            if (health > 0f || IsDefeat)
            {
                return false;
            }

            MarkDefeat();
            return true;
        }

        /// <summary>Victory is final: a defeat can never be upgraded into a win.</summary>
        public bool MarkVictory()
        {
            if (IsVictory || IsDefeat)
            {
                return false;
            }

            IsVictory = true;
            SetDataAsDirty();
            return true;
        }

        /// <summary>Reference boss timer: fires exactly once, ten minutes into a live run.</summary>
        public bool TryTriggerBoss()
        {
            if (HasBossSpawned || IsRunOver || GameSeconds < BossTriggerSeconds)
            {
                return false;
            }

            HasBossSpawned = true;
            SetDataAsDirty();
            return true;
        }

        /// <summary>
        /// Reference spawnMonster: monsters appear just outside the outermost built wall ring, on a
        /// random side, spread along that side but never within <paramref name="spawnOffset"/> of a corner.
        /// </summary>
        public static Vector2 GetRingSpawnPosition(int side, Vector2 statuePosition, float ringWidth, float ringHeight, float random01, float spawnOffset)
        {
            float halfW = ringWidth * 0.5f;
            float halfH = ringHeight * 0.5f;
            float spreadX = (random01 - 0.5f) * (ringWidth - spawnOffset);
            float spreadY = (random01 - 0.5f) * (ringHeight - spawnOffset);

            switch (side)
            {
                case 0:
                    return new Vector2(statuePosition.x + spreadX, statuePosition.y - halfH - spawnOffset);
                case 1:
                    return new Vector2(statuePosition.x + halfW + spawnOffset, statuePosition.y + spreadY);
                case 2:
                    return new Vector2(statuePosition.x + spreadX, statuePosition.y + halfH + spawnOffset);
                default:
                    return new Vector2(statuePosition.x - halfW - spawnOffset, statuePosition.y + spreadY);
            }
        }

        /// <summary>
        /// Fallback used before any wall exists: spawn on a camera edge, <paramref name="cameraSpawnDistance"/>
        /// away from the camera centre. viewWidth / viewHeight are the half extents of what the camera sees.
        /// </summary>
        public static Vector2 GetCameraSpawnPosition(int side, Vector2 cameraPosition, float halfViewWidth, float halfViewHeight, float random01, float cameraSpawnDistance)
        {
            float spreadX = (random01 - 0.5f) * (halfViewWidth * 2f);
            float spreadY = (random01 - 0.5f) * (halfViewHeight * 2f);

            switch (side)
            {
                case 0:
                    return new Vector2(cameraPosition.x + spreadX, cameraPosition.y - cameraSpawnDistance);
                case 1:
                    return new Vector2(cameraPosition.x + cameraSpawnDistance, cameraPosition.y + spreadY);
                case 2:
                    return new Vector2(cameraPosition.x + spreadX, cameraPosition.y + cameraSpawnDistance);
                default:
                    return new Vector2(cameraPosition.x - cameraSpawnDistance, cameraPosition.y + spreadY);
            }
        }
    }
}
