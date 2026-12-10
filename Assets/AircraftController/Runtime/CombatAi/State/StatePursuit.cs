using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// Far away: flies to where the target will be (lead pursuit) at full power.
    /// Close in: flies onto the target's six and controls speed to settle there.
    /// </summary>
    public class StatePursuit : CombatState
    {
        public StatePursuit(AircraftCombatController controller) : base(controller)
        {
        }

        public override void Enter()
        {
        }

        public override void Update(float simulationDeltaTime)
        {
            TrackedTarget target = controller.Awareness.Target;
            if (target == null)
            {
                return;
            }

            CombatAISettings settings = controller.Settings;
            Vector3 position = controller.Transform.position;

            controller.MatchAltitudeOf(target.Position);

            bool isFar = Vector3.Distance(position, target.Position) > settings.closeDistance;
            controller.SetAfterBurner(isFar);

            if (isFar)
            {
                Vector3 leadPoint = CombatManeuvers.LeadPoint(position, Mathf.Max(controller.CurrentSpeed, 1f),
                    target.Position, target.Velocity, settings.maxLeadTime);
                controller.SteerTowards(leadPoint);
                controller.SetDesiredSpeed(controller.MaxSpeed);
                controller.ReleaseBrake();
                return;
            }

            controller.SteerTowards(controller.GetSixPoint(target));
            controller.HoldSixOf(target);
        }

        public override void Exit()
        {
        }
    }
}
