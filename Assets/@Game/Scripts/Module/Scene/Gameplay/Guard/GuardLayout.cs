using ProjectTA.Module.GameConstants;
using UnityEngine;

namespace ProjectTA.Module.Guard
{
    /// <summary>
    /// Where guard foundations stand. Three areas, each on its own ring: area 0 (inner, statue
    /// level 2, 3 foundations, +3 at level 10), area 1 (outer, level 5, 6, +3 at 10) and area 2
    /// (perimeter, level 8, 6, +3 at 10). Plain C# so the build module and the guard controller
    /// place the same slots without sharing state.
    /// </summary>
    public class GuardLayout
    {
        public const int AreaCount = 3;

        /// <summary>Foundations a fully unlocked area can hold: 6 / 9 / 9 = 24 slots.</summary>
        private static readonly int[] MaxCounts = { 6, 9, 9 };

        /// <summary>Slot index an area's foundations start at, so one int addresses any foundation.</summary>
        private static readonly int[] FirstSlots = { 0, 6, 15 };

        public const int TotalSlots = 24;

        public GuardLayout(TerritoryConstants territoryConstants)
        {
            Territory = territoryConstants ?? new TerritoryConstants();
        }

        public TerritoryConstants Territory { get; }

        /// <summary>Guard tier of an area: 3 inner, 5 outer, 10 perimeter. Drives hp and price.</summary>
        public static int GetTierForArea(int area)
        {
            if (area >= 2)
            {
                return 10;
            }

            return area >= 1 ? 5 : 3;
        }

        /// <summary>The ring an area's foundations stand on.</summary>
        public static int GetRingIndex(int area)
        {
            return Mathf.Clamp(area, 0, AreaCount - 1);
        }

        public static int GetFirstSlot(int area)
        {
            return FirstSlots[Mathf.Clamp(area, 0, AreaCount - 1)];
        }

        public static int GetAreaForSlot(int slot)
        {
            if (slot >= FirstSlots[2])
            {
                return 2;
            }

            return slot >= FirstSlots[1] ? 1 : 0;
        }

        /// <summary>Everything the area can ever hold, level-10 bonus included.</summary>
        public static int GetMaxCount(int area)
        {
            return MaxCounts[Mathf.Clamp(area, 0, AreaCount - 1)];
        }

        /// <summary>Foundations the statue level has handed out in this area so far.</summary>
        public static int GetUnlockedCount(int area, int statueLevel)
        {
            switch (Mathf.Clamp(area, 0, AreaCount - 1))
            {
                case 0:
                    if (statueLevel >= 10)
                    {
                        return 6;
                    }

                    return statueLevel >= 2 ? 3 : 0;
                case 1:
                    if (statueLevel >= 10)
                    {
                        return 9;
                    }

                    return statueLevel >= 5 ? 6 : 0;
                default:
                    if (statueLevel >= 10)
                    {
                        return 9;
                    }

                    return statueLevel >= 8 ? 6 : 0;
            }
        }

        /// <summary>
        /// Foundations sit evenly around the ring's inscribed circle, starting at the top. The ring is
        /// always divided by the area's maximum count, so the level-10 bonus fills the gaps instead of
        /// moving every existing guard.
        /// </summary>
        public Vector2 GetFoundationPosition(int area, int indexInArea)
        {
            int ring = GetRingIndex(area);
            Vector2 size = Territory.GetRingSize(ring);
            float radius = Mathf.Min(size.x, size.y) * 0.4f;
            int slots = Mathf.Max(1, GetMaxCount(area));
            float angle = -Mathf.PI * 0.5f + indexInArea * Mathf.PI * 2f / slots;

            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        /// <summary>Territory 0 is the inner ring; everything outside its rectangle is "outer".</summary>
        public bool IsInsideRing(Vector2 position, int ringIndex)
        {
            Vector2 size = Territory.GetRingSize(ringIndex);
            return Mathf.Abs(position.x) <= size.x * 0.5f && Mathf.Abs(position.y) <= size.y * 0.5f;
        }
    }
}
