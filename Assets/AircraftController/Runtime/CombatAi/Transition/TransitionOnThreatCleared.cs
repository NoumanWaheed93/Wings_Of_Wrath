namespace AircraftController.CombatAI
{
    /// <summary>
    /// Leaves the evade state once nobody is on our tail, the minimum evade time has passed,
    /// and the defensive maneuver being flown is finished.
    /// The pursuit state it leads to drops to idle by itself if there is no target either.
    /// </summary>
    public class TransitionOnThreatCleared : CombatTransition
    {
        public TransitionOnThreatCleared(CombatState to, AircraftCombatController controller) : base(to, controller)
        {
        }

        public override bool IsTriggered()
        {
            return controller.Awareness.IsThreatened == false
                && controller.StateMachine.CurrentState.TimeInState >= controller.Settings.minEvadeTime
                && controller.StateEvade.IsManeuverFinished;
        }
    }
}
