using UnityEngine;

namespace ProjectTA.Module.GameFlow
{
    /// <summary>
    /// Kill freeze: the run's time scale drops for a few frames so a kill lands instead of scrolling
    /// past. Counted on unscaled seconds on purpose — the freeze scales time down, so a scaled clock
    /// would stretch its own countdown by the same factor.
    /// </summary>
    public class HitStopModel
    {
        private float _remaining;

        public bool IsActive => _remaining > 0f;

        public float Remaining => _remaining;

        /// <summary>Overlapping requests: the longer freeze wins, a shorter one never cuts it short.</summary>
        public void Request(float seconds)
        {
            if (seconds > _remaining)
            {
                _remaining = seconds;
            }
        }

        /// <summary>True on the tick the freeze ran out, so the caller restores the scale once.</summary>
        public bool Tick(float unscaledDeltaSeconds)
        {
            if (_remaining <= 0f)
            {
                return false;
            }

            _remaining = Mathf.Max(0f, _remaining - unscaledDeltaSeconds);
            return _remaining <= 0f;
        }

        public void Clear()
        {
            _remaining = 0f;
        }
    }
}
