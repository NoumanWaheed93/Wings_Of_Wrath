namespace AircraftController
{
    /// <summary>
    /// Takes over the speed of a player-flown aircraft while it has something better to suggest,
    /// e.g. the combat AI holding a target's six. The player keeps steering.
    /// </summary>
    public interface IPlayerSpeedAssist
    {
        /// <summary>
        /// Returns false when there is no assist right now, and the player's own speed should be used.
        /// </summary>
        bool TryGetDesiredSpeed(out float desiredSpeed);

        /// <summary>
        /// The assist may have applied the airbrake. Called when the player's own speed is used again.
        /// </summary>
        void OnAssistEnded();
    }
}
