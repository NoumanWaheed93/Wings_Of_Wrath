using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// A hostile is on our tail: break hard away from its side at full power.
    /// </summary>
    public class StateEvade : CombatState
    {
        private const float BreakPointDistance = 500f;

        private Vector3 lastThreatPosition;

        public StateEvade(AircraftCombatController controller) : base(controller)
        {
        }

        public override void Enter()
        {
            controller.SetAfterBurner(true);
            controller.SetDesiredSpeed(controller.MaxSpeed);
            controller.ReleaseBrake();
        }

        public override void Update(float simulationDeltaTime)
        {
            // Keep breaking from the last known threat position for the minimum evade time, even if it slipped out of view.
            TrackedTarget threat = controller.Awareness.Threat;
            if (threat != null)
            {
                lastThreatPosition = threat.Position;
            }

            controller.SteerTowards(CombatManeuvers.BreakTurnPoint(controller.Transform, lastThreatPosition, BreakPointDistance),
                controller.Settings.evadeStaminaReserve);
            controller.SetDesiredSpeed(controller.MaxSpeed);
        }

        public override void Exit()
        {
            controller.SetAfterBurner(false);
        }
    }
}
