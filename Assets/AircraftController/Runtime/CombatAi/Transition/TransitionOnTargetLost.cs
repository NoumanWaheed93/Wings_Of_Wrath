namespace AircraftController.CombatAI
{
    public class TransitionOnTargetLost : CombatTransition
    {
        public TransitionOnTargetLost(CombatState to, AircraftCombatController controller) : base(to, controller)
        {
        }

        public override bool IsTriggered()
        {
            return controller.Awareness.HasTarget == false;
        }
    }
}
