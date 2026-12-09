using System.Collections.Generic;
using ProjectTA.Utility;
using UnityEngine;

namespace ProjectTA.Module.GameFlow
{
    /// <summary>
    /// Balance pass 2 spawn budget: a fixed monster quota per phase, 40 % FSA (fixed role split)
    /// and 60 % ASA (the adaptive scores bend the split). Totals per phase are 37 / 50 / 60 / 97 /
    /// 130 — 374 over ten minutes — and the last one is paced over two minutes so the boss never
    /// arrives into a hundred-and-thirty-monster wall.
    ///
    /// Pure arithmetic, so the whole table is testable without a scene.
    /// </summary>
    public static class SpawnQuota
    {
        public const int PhaseCount = 5;

        /// <summary>FSA share of every phase's quota; the remaining 60 % is ASA's.</summary>
        private const float FsaShare = 0.4f;

        /// <summary>Where the boss phase starts. The boss itself is GameFlowModel's own trigger.</summary>
        public const float BossPhaseSeconds = 600f;

        private static readonly float[] Starts = { 0f, 240f, 360f, 480f, 600f };
        private static readonly float[] Durations = { 240f, 120f, 120f, 120f, 120f };

        /// <summary>Per phase, indexed by <see cref="EnumManager.MonsterKind"/>: Stacker, Waltroy, Deasor.</summary>
        private static readonly int[][] Totals =
        {
            new[] { 37, 0, 0 },
            new[] { 25, 0, 25 },
            new[] { 25, 18, 17 },
            new[] { 37, 30, 30 },
            new[] { 50, 40, 40 }
        };

        /// <summary>Phase index for a clock reading; the boss phase also covers everything after ten minutes.</summary>
        public static int PhaseIndex(float gameSeconds)
        {
            for (int i = PhaseCount - 1; i > 0; i--)
            {
                if (gameSeconds >= Starts[i])
                {
                    return i;
                }
            }

            return 0;
        }

        public static float PhaseStartSeconds(int phase)
        {
            return Starts[Mathf.Clamp(phase, 0, PhaseCount - 1)];
        }

        public static float PhaseDurationSeconds(int phase)
        {
            return Durations[Mathf.Clamp(phase, 0, PhaseCount - 1)];
        }

        public static int PhaseTotal(int phase)
        {
            int[] totals = Totals[Mathf.Clamp(phase, 0, PhaseCount - 1)];
            return totals[0] + totals[1] + totals[2];
        }

        /// <summary>The whole run's budget: 374 monsters over ten minutes.</summary>
        public static int RunTotal
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < PhaseCount; i++)
                {
                    sum += PhaseTotal(i);
                }

                return sum;
            }
        }

        /// <summary>
        /// Builds one phase's ordered spawn plan. The first 40 % of every role's quota is FSA and
        /// fixed; the rest is ASA, split by the phase mix bent towards Waltroy by turtle play and
        /// towards Deasor by guard-led play. Roles the phase does not field stay out of the ASA split.
        /// </summary>
        public static void BuildPlan(int phase, float turtleScore, float guardScore, List<EnumManager.MonsterKind> plan)
        {
            plan.Clear();

            int[] total = Totals[Mathf.Clamp(phase, 0, PhaseCount - 1)];
            int[] count = new int[3];
            int fsaSum = 0;
            for (int k = 0; k < 3; k++)
            {
                count[k] = Mathf.RoundToInt(total[k] * FsaShare);
                fsaSum += count[k];
            }

            int asaPool = total[0] + total[1] + total[2] - fsaSum;
            if (asaPool > 0)
            {
                float[] weight = new float[3];
                for (int k = 0; k < 3; k++)
                {
                    weight[k] = fsaSum > 0 ? (float)count[k] / fsaSum : 0f;
                }

                // Only a role the phase already fields can be pulled harder.
                if (total[1] > 0)
                {
                    weight[1] += 0.35f * Mathf.Clamp01(turtleScore);
                }

                if (total[2] > 0)
                {
                    weight[2] += 0.25f * Mathf.Clamp01(guardScore);
                }

                float weightSum = weight[0] + weight[1] + weight[2];
                if (weightSum <= 0f)
                {
                    weight[0] = 1f;
                    weightSum = 1f;
                }

                int[] asa = Allocate(asaPool, weight, weightSum);
                for (int k = 0; k < 3; k++)
                {
                    count[k] += asa[k];
                }
            }

            // Bresenham interleave, so no phase opens with its whole stack of one role.
            int[] remaining = { count[0], count[1], count[2] };
            int[] placed = new int[3];
            int left = count[0] + count[1] + count[2];
            while (left > 0)
            {
                int pick = -1;
                float best = float.MaxValue;
                for (int k = 0; k < 3; k++)
                {
                    if (remaining[k] <= 0)
                    {
                        continue;
                    }

                    float score = (placed[k] + 1f) / count[k];
                    if (score < best)
                    {
                        best = score;
                        pick = k;
                    }
                }

                if (pick < 0)
                {
                    break;
                }

                plan.Add((EnumManager.MonsterKind)pick);
                placed[pick]++;
                remaining[pick]--;
                left--;
            }
        }

        /// <summary>Largest-remainder split of <paramref name="pool"/> items over the weights.</summary>
        private static int[] Allocate(int pool, float[] weight, float weightSum)
        {
            int[] result = new int[3];
            float[] remainder = new float[3];
            int used = 0;

            for (int k = 0; k < 3; k++)
            {
                float exact = pool * weight[k] / weightSum;
                result[k] = Mathf.FloorToInt(exact);
                remainder[k] = exact - result[k];
                used += result[k];
            }

            while (used < pool)
            {
                int pick = remainder[0] >= remainder[1]
                    ? (remainder[0] >= remainder[2] ? 0 : 2)
                    : (remainder[1] >= remainder[2] ? 1 : 2);
                result[pick]++;
                remainder[pick] = -1f;
                used++;
            }

            return result;
        }
    }
}
