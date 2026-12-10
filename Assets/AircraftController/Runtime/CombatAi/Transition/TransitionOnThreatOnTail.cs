namespace AircraftController.CombatAI
{
    public class TransitionOnThreatOnTail : CombatTransition
    {
        public TransitionOnThreatOnTail(CombatState to, AircraftCombatController controller) : base(to, controller)
        {
        }

        public override bool IsTriggered()
        {
            return controller.Awareness.IsThreatened;
        }
    }
}
