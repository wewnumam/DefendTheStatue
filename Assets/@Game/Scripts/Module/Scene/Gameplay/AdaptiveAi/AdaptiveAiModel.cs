using Agate.MVC.Base;
using UnityEngine;

namespace ProjectTA.Module.AdaptiveAi
{
    /// <summary>
    /// GDD §14 adaptive difficulty, split into the two spawn systems it really is.
    ///
    /// FSA (Fixed Spawn Algorithm) owns the tempo: the time-based interval and the phase mix, both
    /// straight off the GDD table.
    ///
    /// ASA (Adaptive Spawn Algorithm) owns the composition: every <see cref="ProfileWindowSeconds"/>
    /// it reads how the player actually played — camping the statue, camping the walls, or letting the
    /// guards do the killing — and swaps the spawn mix to answer it. A struggling player also gets a
    /// slower spawn clock, which is the "cupu" safety net.
    /// </summary>
    public enum AdaptiveProfile
    {
        /// <summary>No clear habit: FSA's phase mix stays in charge.</summary>
        Balanced = 0,

        /// <summary>Sitting in the statue's heal radius: Waltroys press the siege per GDD §14.</summary>
        StatueCamp = 1,

        /// <summary>Hiding inside the walls but away from the statue: Waltroys break structures.</summary>
        WallCamp = 2,

        /// <summary>Letting the guards do the killing: Deasors hunt guards.</summary>
        GuardReliant = 3
    }

    public class AdaptiveAiModel : BaseModel
    {
        /// <summary>Seconds the turtle score takes to catch up to the player's behaviour.</summary>
        public const float SmoothingSeconds = 20f;

        /// <summary>GDD §14: monster quality buff never passes 1.5x.</summary>
        public const float MaxMonsterBuff = 1.5f;

        /// <summary>GDD §14 safety net: below this health fraction the threat is halved.</summary>
        public const float SafetyThreshold = 0.25f;

        /// <summary>ASA: how long one read of the player's habit lasts.</summary>
        public const float ProfileWindowSeconds = 30f;

        /// <summary>A window shorter than this many samples is a hitch, not a habit.</summary>
        public const int MinProfileSamples = 10;

        /// <summary>Guard-kill share that counts as "the guards are doing the work".</summary>
        public const float GuardReliantShare = 0.5f;

        /// <summary>Share of the window the player must hold a camp before it names the profile.</summary>
        public const float CampShare = 0.5f;

        /// <summary>Slowest spawn clock a struggling run gets (0.6 = 40 % fewer spawns).</summary>
        public const float StrugglingSpawnRate = 0.6f;

        public float TurtleScore { get; private set; }
        public float GuardScore { get; private set; }
        public float NeglectScore { get; private set; }
        public float Threat { get; private set; }

        /// <summary>ASA verdict for the current window; Balanced hands the mix back to the FSA phase table.</summary>
        public AdaptiveProfile Profile { get; private set; }

        /// <summary>1.0 normally, down to <see cref="StrugglingSpawnRate"/> while the run is going badly.</summary>
        public float SpawnRateMultiplier { get; private set; } = 1f;

        /// <summary>What a monster gets on spawn: 1.0 at zero threat, 1.5 at full threat.</summary>
        public float MonsterBuff => 1f + (MaxMonsterBuff - 1f) * Threat;

        private int _guardShots;
        private int _playerKills;
        private int _guardKills;
        private int _otherKills;

        private float _windowSeconds;
        private int _windowSamples;
        private int _atStatueSamples;
        private int _inTerritorySamples;
        private int _windowPlayerKills;
        private int _windowGuardKills;
        private int _windowOtherKills;

        public void RegisterPlayerKill()
        {
            _playerKills++;
            _windowPlayerKills++;
        }

        public void RegisterGuardKill()
        {
            _guardKills++;
            _windowGuardKills++;
        }

        /// <summary>Tower/ally kills still count in the denominator: the guard share is over all kills.</summary>
        public void RegisterOtherKill()
        {
            _otherKills++;
            _windowOtherKills++;
        }

        /// <summary>
        /// Reference: the guard score is "guard kills vs total". A hit now carries its source, so the
        /// real kill share is used; guard shots stay as the fallback for runs before any kill lands.
        /// </summary>
        public void RegisterGuardShot()
        {
            _guardShots++;
        }

        /// <summary>One tick of inputs; every number comes from a message, never from another module.</summary>
        public void Tick(
            float deltaSeconds,
            bool playerNearStatue,
            int monstersNearStatue,
            float statueHealthFraction,
            float playerHealthFraction,
            bool playerInsideTerritory = false)
        {
            if (deltaSeconds <= 0f)
            {
                return;
            }

            // Turtle: camping the statue while nothing threatens it.
            float turtleTarget = playerNearStatue && monstersNearStatue == 0 ? 1f : 0f;
            TurtleScore = Mathf.MoveTowards(
                TurtleScore, turtleTarget, deltaSeconds / SmoothingSeconds);

            if (_guardKills > 0)
            {
                int killTotal = _guardKills + _playerKills + _otherKills;
                GuardScore = (float)_guardKills / killTotal;
            }
            else
            {
                // No guard kill yet: the firing share still reads as the guard's involvement.
                int totalInvolvement = _guardShots + _playerKills;
                GuardScore = totalInvolvement <= 0 ? 0f : (float)_guardShots / totalInvolvement;
            }

            // Neglect: the statue is hurt and something is standing on it.
            NeglectScore = Mathf.Clamp01(
                (1f - Mathf.Clamp01(statueHealthFraction)) * 0.7f
                + (monstersNearStatue > 0 ? 0.3f : 0f));

            float threat = 0.4f * TurtleScore + 0.3f * GuardScore + 0.3f * NeglectScore;

            if (statueHealthFraction < SafetyThreshold || playerHealthFraction < SafetyThreshold)
            {
                threat *= 0.5f;
            }

            Threat = Mathf.Clamp01(threat);

            // GDD §14 "cupu" net: a run that is losing gets fewer monsters, not only weaker ones.
            float struggle = Mathf.Clamp01(
                (1f - Mathf.Clamp01(statueHealthFraction)) * 0.7f
                + (1f - Mathf.Clamp01(playerHealthFraction)) * 0.3f);
            SpawnRateMultiplier = Mathf.Lerp(1f, StrugglingSpawnRate, struggle);

            AccumulateProfileWindow(deltaSeconds, playerNearStatue, playerInsideTerritory);
            SetDataAsDirty();
        }

        /// <summary>
        /// ASA sampling. Every sample is one tick of "where did the player stand": at the statue, inside
        /// the walls, or neither. At the end of the window the habit with the clearest majority decides
        /// the profile, and the guard-kill share outranks both because it names who is doing the killing.
        /// </summary>
        private void AccumulateProfileWindow(float deltaSeconds, bool atStatue, bool insideTerritory)
        {
            _windowSeconds += deltaSeconds;
            _windowSamples++;

            if (atStatue)
            {
                _atStatueSamples++;
            }

            if (insideTerritory)
            {
                _inTerritorySamples++;
            }

            if (_windowSeconds < ProfileWindowSeconds || _windowSamples < MinProfileSamples)
            {
                return;
            }

            int kills = _windowPlayerKills + _windowGuardKills + _windowOtherKills;
            float guardShare = kills > 0 ? (float)_windowGuardKills / kills : 0f;
            float statueShare = (float)_atStatueSamples / _windowSamples;
            float territoryShare = (float)_inTerritorySamples / _windowSamples;

            if (guardShare >= GuardReliantShare)
            {
                Profile = AdaptiveProfile.GuardReliant;
            }
            else if (territoryShare >= CampShare && statueShare < CampShare)
            {
                Profile = AdaptiveProfile.WallCamp;
            }
            else if (statueShare >= CampShare)
            {
                Profile = AdaptiveProfile.StatueCamp;
            }
            else
            {
                Profile = AdaptiveProfile.Balanced;
            }

            _windowSeconds = 0f;
            _windowSamples = 0;
            _atStatueSamples = 0;
            _inTerritorySamples = 0;
            _windowPlayerKills = 0;
            _windowGuardKills = 0;
            _windowOtherKills = 0;
        }

        public void Reset()
        {
            TurtleScore = 0f;
            GuardScore = 0f;
            NeglectScore = 0f;
            Threat = 0f;
            Profile = AdaptiveProfile.Balanced;
            SpawnRateMultiplier = 1f;
            _guardShots = 0;
            _playerKills = 0;
            _guardKills = 0;
            _otherKills = 0;
            _windowSeconds = 0f;
            _windowSamples = 0;
            _atStatueSamples = 0;
            _inTerritorySamples = 0;
            _windowPlayerKills = 0;
            _windowGuardKills = 0;
            _windowOtherKills = 0;
            SetDataAsDirty();
        }
    }
}
