namespace AircraftController.CombatAI
{
    /// <summary>
    /// Weaves left and right of the original heading, <see cref="CombatAISettings.zigZagAngle"/> each way,
    /// for <see cref="CombatAISettings.zigZagLegs"/> legs. The first leg turns away from the threat.
    /// </summary>
    public class ZigZagManeuver : DefensiveManeuver
    {
        private int leg;

        public ZigZagManeuver(AircraftCombatController controller) : base(controller)
        {
        }

        protected override void OnBegin()
        {
            leg = 0;
        }

        protected override void Fly(float simulationDeltaTime)
        {
            float side = leg % 2 == 0 ? BreakDirection : -BreakDirection;
            if (TurnUntil(side * controller.Settings.zigZagAngle) == false)
            {
                return;
            }

            leg++;
            if (leg >= controller.Settings.zigZagLegs)
            {
                IsFinished = true;
            }
        }

        public override string ToString()
        {
            return "Zig-zag";
        }
    }
}
