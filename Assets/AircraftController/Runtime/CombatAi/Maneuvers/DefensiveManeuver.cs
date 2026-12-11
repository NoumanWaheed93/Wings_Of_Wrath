using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// A scripted turn flown while a threat is on our tail. Tracks how far the aircraft has actually turned
    /// since it began, so it works whatever the aircraft's turn rate is.
    /// Turns are flown at <see cref="CombatAISettings.evadeTurnHardness"/>, eased off near the wanted heading.
    /// </summary>
    public abstract class DefensiveManeuver
    {
        /// <summary>Within this many degrees of the wanted heading, the turn input is eased off.</summary>
        private const float EaseOutAngle = 20f;
        /// <summary>Eased input never drops below this share, so the last degrees are still flown.</summary>
        private const float MinEasedInput = 0.2f;
        /// <summary>A heading this close to the wanted one counts as reached, in degrees.</summary>
        protected const float HeadingTolerance = 5f;

        protected readonly AircraftCombatController controller;

        public bool IsFinished { get; protected set; }

        /// <summary>
        /// Degrees turned since <see cref="Begin"/>, positive to the right. Keeps counting past 180.
        /// </summary>
        protected float TurnedAngle { get; private set; }

        /// <summary>+1 for right, -1 for left: away from the threat when the maneuver began.</summary>
        protected float BreakDirection { get; private set; }

        private Vector3 previousForward;

        protected DefensiveManeuver(AircraftCombatController controller)
        {
            this.controller = controller;
        }

        public void Begin(Vector3 threatPosition)
        {
            IsFinished = false;
            TurnedAngle = 0f;
            previousForward = CombatManeuvers.Flatten(controller.Transform.forward);
            BreakDirection = CombatManeuvers.TurnDirectionAwayFrom(controller.Transform, threatPosition);
            OnBegin();
        }

        public void Update(float simulationDeltaTime)
        {
            Vector3 forward = CombatManeuvers.Flatten(controller.Transform.forward);
            TurnedAngle += Vector3.SignedAngle(previousForward, forward, Vector3.up);
            previousForward = forward;

            if (IsFinished == false)
            {
                Fly(simulationDeltaTime);
            }
        }

        protected virtual void OnBegin()
        {
        }

        /// <summary>Sets the turn input for this frame, and <see cref="IsFinished"/> when done.</summary>
        protected abstract void Fly(float simulationDeltaTime);

        /// <summary>
        /// Turns towards <paramref name="wantedTurnedAngle"/> (measured like <see cref="TurnedAngle"/>).
        /// Returns true once it is reached.
        /// </summary>
        protected bool TurnUntil(float wantedTurnedAngle)
        {
            float remaining = wantedTurnedAngle - TurnedAngle;
            if (Mathf.Abs(remaining) <= HeadingTolerance)
            {
                controller.SetTurnInput(0f, controller.Settings.evadeStaminaReserve);
                return true;
            }

            float ease = Mathf.Clamp(Mathf.Abs(remaining) / EaseOutAngle, MinEasedInput, 1f);
            float input = Mathf.Sign(remaining) * controller.Settings.evadeTurnHardness * ease;
            controller.SetTurnInput(input, controller.Settings.evadeStaminaReserve);
            return false;
        }
    }
}
