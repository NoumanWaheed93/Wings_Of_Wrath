using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// Closes in on the target by flying to where it will be (lead pursuit).
    /// Runs at full speed while far away, and settles a little above the target's speed when close.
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

            Vector3 leadPoint = CombatManeuvers.LeadPoint(position, Mathf.Max(controller.CurrentSpeed, 1f),
                target.Position, target.Velocity, settings.maxLeadTime);
            controller.SteerTowards(leadPoint);
            controller.MatchAltitudeOf(target.Position);

            bool isFar = Vector3.Distance(position, target.Position) > settings.closeDistance;
            controller.SetDesiredSpeed(isFar ? controller.MaxSpeed : target.Speed + settings.closureSpeed);
            controller.SetAfterBurner(isFar);
        }

        public override void Exit()
        {
        }
    }
}
