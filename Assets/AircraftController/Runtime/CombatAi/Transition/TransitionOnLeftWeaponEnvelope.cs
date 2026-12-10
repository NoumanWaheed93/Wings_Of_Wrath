namespace AircraftController.CombatAI
{
    /// <summary>
    /// Uses a larger envelope than <see cref="TransitionOnEnteredWeaponEnvelope"/>, so the AI does not flicker between pursuit and attack at the edge.
    /// </summary>
    public class TransitionOnLeftWeaponEnvelope : CombatTransition
    {
        public TransitionOnLeftWeaponEnvelope(CombatState to, AircraftCombatController controller) : base(to, controller)
        {
        }

        public override bool IsTriggered()
        {
            TrackedTarget target = controller.Awareness.Target;
            return target == null || controller.IsInWeaponEnvelope(target, controller.Settings.envelopeExitMargin) == false;
        }
    }
}
