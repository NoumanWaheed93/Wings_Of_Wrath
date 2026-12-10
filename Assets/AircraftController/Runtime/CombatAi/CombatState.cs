namespace AircraftController.CombatAI
{
    /// <summary>
    /// A combat state only describes what the aircraft does while it is active.
    /// Leaving the state is the job of a <see cref="CombatTransition"/>, so states never know about each other.
    /// </summary>
    public abstract class CombatState
    {
        protected readonly AircraftCombatController controller;

        /// <summary>
        /// Seconds since this state was entered. Kept by the <see cref="CombatStateMachine"/>.
        /// </summary>
        public float TimeInState { get; internal set; }

        protected CombatState(AircraftCombatController controller)
        {
            this.controller = controller;
        }

        public abstract void Enter();

        public abstract void Update(float simulationDeltaTime);

        public abstract void Exit();
    }
}
