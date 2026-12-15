namespace ProjectTA.Message
{
    /// <summary>
    /// A press the run refused: not enough essence, a locked or cooling skill, no arrows. Published by
    /// whoever did the refusing so the HUD can answer — a refusal with no answer reads as a broken button.
    /// </summary>
    public struct ActionDeniedMessage
    {
        public ActionDeniedMessage(string reason)
        {
            Reason = reason;
        }

        public string Reason { get; }
    }

    /// <summary>GDD §15 accessibility: the player asked for fewer effects, and it is saved with the settings.</summary>
    public struct ToggleReduceMotionMessage
    {
        public ToggleReduceMotionMessage(bool reduceMotion)
        {
            ReduceMotion = reduceMotion;
        }

        public bool ReduceMotion { get; }
    }
}
