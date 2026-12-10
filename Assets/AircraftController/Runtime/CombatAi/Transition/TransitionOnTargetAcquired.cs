namespace AircraftController.CombatAI
{
    public class TransitionOnTargetAcquired : CombatTransition
    {
        public TransitionOnTargetAcquired(CombatState to, AircraftCombatController controller) : base(to, controller)
        {
        }

        public override bool IsTriggered()
        {
            return controller.Awareness.HasTarget;
        }
    }
}
