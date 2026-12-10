namespace AircraftController.CombatAI
{
    /// <summary>
    /// Owns the condition that leads out of one combat state into another.
    /// Registered on the <see cref="CombatStateMachine"/> per source state.
    /// </summary>
    public abstract class CombatTransition
    {
        protected readonly AircraftCombatController controller;

        /// <summary>
        /// The state to enter when this transition is triggered.
        /// </summary>
        public CombatState To { get; }

        protected CombatTransition(CombatState to, AircraftCombatController controller)
        {
            To = to;
            this.controller = controller;
        }

        public abstract bool IsTriggered();
    }
}
