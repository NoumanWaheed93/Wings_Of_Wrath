namespace AircraftController.CombatAI
{
    /// <summary>
    /// Turns a fixed angle away from the threat: 180 degrees to face it, or 90 degrees to cross its nose.
    /// </summary>
    public class TurnManeuver : DefensiveManeuver
    {
        private readonly float angle;

        public TurnManeuver(AircraftCombatController controller, float angle) : base(controller)
        {
            this.angle = angle;
        }

        protected override void Fly(float simulationDeltaTime)
        {
            if (TurnUntil(BreakDirection * angle))
            {
                IsFinished = true;
            }
        }

        public override string ToString()
        {
            return $"Turn {angle:0}";
        }
    }
}
