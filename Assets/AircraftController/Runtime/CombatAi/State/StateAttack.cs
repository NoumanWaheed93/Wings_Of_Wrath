using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// The target is inside a weapon envelope: keep the nose on it, control speed to stay on its six, and fire.
    /// </summary>
    public class StateAttack : CombatState
    {
        public StateAttack(AircraftCombatController controller) : base(controller)
        {
        }

        public override void Enter()
        {
            controller.SetAfterBurner(false);
        }

        public override void Update(float simulationDeltaTime)
        {
            TrackedTarget target = controller.Awareness.Target;
            if (target == null)
            {
                return;
            }

            Vector3 aimPoint = target.Position + target.Velocity * controller.Settings.attackLeadTime;
            controller.SteerTowards(aimPoint);
            controller.MatchAltitudeOf(target.Position);
            controller.HoldSixOf(target);

            controller.FireWeaponsAt(target);
        }

        public override void Exit()
        {
        }
    }
}
