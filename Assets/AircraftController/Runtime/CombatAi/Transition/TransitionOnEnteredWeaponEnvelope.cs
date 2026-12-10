namespace AircraftController.CombatAI
{
    public class TransitionOnEnteredWeaponEnvelope : CombatTransition
    {
        public TransitionOnEnteredWeaponEnvelope(CombatState to, AircraftCombatController controller) : base(to, controller)
        {
        }

        public override bool IsTriggered()
        {
            TrackedTarget target = controller.Awareness.Target;
            return target != null && controller.IsInWeaponEnvelope(target);
        }
    }
}
