namespace AircraftController.CombatAI
{
    /// <summary>
    /// Not in combat. The fallback controller flies the aircraft; this state only waits for a target.
    /// </summary>
    public class StateIdle : CombatState
    {
        public StateIdle(AircraftCombatController controller) : base(controller)
        {
        }

        public override void Enter()
        {
            // Holding a six may have left the airbrake on.
            controller.ReleaseBrake();
        }

        public override void Update(float simulationDeltaTime)
        {
        }

        public override void Exit()
        {
        }
    }
}
