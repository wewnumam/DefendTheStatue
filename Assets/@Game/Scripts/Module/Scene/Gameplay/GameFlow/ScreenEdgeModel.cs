using UnityEngine;

namespace ProjectTA.Module.GameFlow
{
    /// <summary>
    /// Where an off-screen spawn gets announced. Monsters appear just outside the camera, so the only
    /// honest telegraph is a marker pinned to the screen border in the direction they came from.
    /// </summary>
    public static class ScreenEdgeModel
    {
        /// <summary>
        /// Clamps a viewport point (0..1 on both axes) the given fraction inside the border, so the marker
        /// stays on screen. A point that is already inside comes back unchanged.
        /// </summary>
        public static Vector2 ClampViewport(Vector2 viewport, float margin)
        {
            float inset = Mathf.Clamp(margin, 0f, 0.45f);
            return new Vector2(
                Mathf.Clamp(viewport.x, inset, 1f - inset),
                Mathf.Clamp(viewport.y, inset, 1f - inset));
        }
    }
}
