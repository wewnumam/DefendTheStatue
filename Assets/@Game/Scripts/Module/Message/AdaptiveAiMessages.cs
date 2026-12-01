namespace ProjectTA.Message
{
    /// <summary>
    /// GDD §14: the difficulty dial. Threat is 0..1; the buff is what a freshly spawned monster gets
    /// (1.0 .. 1.5x on hp, damage and speed).
    /// </summary>
    public struct ThreatLevelMessage
    {
        public ThreatLevelMessage(float threat, float monsterBuff)
            : this(threat, monsterBuff, 0f, 0f)
        {
        }

        public ThreatLevelMessage(float threat, float monsterBuff, float turtleScore, float guardScore)
            : this(threat, monsterBuff, turtleScore, guardScore, Module.AdaptiveAi.AdaptiveProfile.Balanced, 1f)
        {
        }

        public ThreatLevelMessage(
            float threat,
            float monsterBuff,
            float turtleScore,
            float guardScore,
            Module.AdaptiveAi.AdaptiveProfile profile,
            float spawnRateMultiplier)
        {
            Threat = threat;
            MonsterBuff = monsterBuff;
            TurtleScore = turtleScore;
            GuardScore = guardScore;
            Profile = profile;
            SpawnRateMultiplier = spawnRateMultiplier;
        }

        public float Threat { get; }
        public float MonsterBuff { get; }

        /// <summary>GDD §14: camping speeds the spawn clock and pulls more Waltroys.</summary>
        public float TurtleScore { get; }

        /// <summary>GDD §14: guard-led kills pull more Deasors.</summary>
        public float GuardScore { get; }

        /// <summary>ASA verdict: which role the next thirty seconds of spawns should lean on.</summary>
        public Module.AdaptiveAi.AdaptiveProfile Profile { get; }

        /// <summary>How fast the spawn clock runs: 1 normal, down to 0.6 for a struggling run.</summary>
        public float SpawnRateMultiplier { get; }
    }
}
