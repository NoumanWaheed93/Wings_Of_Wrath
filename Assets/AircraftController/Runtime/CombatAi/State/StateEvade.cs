using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// A hostile is on our tail: fly a defensive maneuver at full power. The maneuver is picked by the weights in
    /// <see cref="CombatAISettings"/>, and another one is picked when it finishes while the threat is still there.
    /// </summary>
    public class StateEvade : CombatState
    {
        private readonly DefensiveManeuver turn180;
        private readonly DefensiveManeuver turn90;
        private readonly DefensiveManeuver zigZag;

        private Vector3 lastThreatPosition;

        /// <summary>The maneuver being flown, or null outside this state.</summary>
        public DefensiveManeuver CurrentManeuver { get; private set; }

        /// <summary>True when no maneuver is being flown, so the state can be left without cutting one short.</summary>
        public bool IsManeuverFinished => CurrentManeuver == null || CurrentManeuver.IsFinished;

        public StateEvade(AircraftCombatController controller) : base(controller)
        {
            turn180 = new TurnManeuver(controller, 180f);
            turn90 = new TurnManeuver(controller, 90f);
            zigZag = new ZigZagManeuver(controller);
        }

        public override void Enter()
        {
            controller.SetAfterBurner(true);
            controller.SetDesiredSpeed(controller.MaxSpeed);
            controller.ReleaseBrake();

            RememberThreatPosition();
            BeginManeuver();
        }

        public override void Update(float simulationDeltaTime)
        {
            bool isThreatened = RememberThreatPosition();

            if (CurrentManeuver.IsFinished && isThreatened)
            {
                BeginManeuver();
            }

            CurrentManeuver.Update(simulationDeltaTime);
            controller.SetDesiredSpeed(controller.MaxSpeed);
        }

        public override void Exit()
        {
            controller.SetAfterBurner(false);
            CurrentManeuver = null;
        }

        /// <summary>
        /// Keeps the last known threat position, so a maneuver can begin even if the threat just slipped out of view.
        /// </summary>
        private bool RememberThreatPosition()
        {
            TrackedTarget threat = controller.Awareness.Threat;
            if (threat == null)
            {
                return false;
            }

            lastThreatPosition = threat.Position;
            return true;
        }

        private void BeginManeuver()
        {
            CurrentManeuver = PickManeuver();
            CurrentManeuver.Begin(lastThreatPosition);
        }

        private DefensiveManeuver PickManeuver()
        {
            CombatAISettings settings = controller.Settings;
            float total = settings.turn180Weight + settings.turn90Weight + settings.zigZagWeight;
            if (total <= 0f)
            {
                return turn90;
            }

            float roll = Random.value * total;
            if (roll < settings.turn180Weight)
            {
                return turn180;
            }
            if (roll < settings.turn180Weight + settings.turn90Weight)
            {
                return turn90;
            }
            return zigZag;
        }
    }
}
