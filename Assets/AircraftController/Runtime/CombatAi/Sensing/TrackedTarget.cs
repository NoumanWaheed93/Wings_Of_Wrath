using TargetingSystem;
using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// A contact the combat AI is following over time. <see cref="ITargetable"/> only gives a transform,
    /// so the velocity is estimated from how the position changes between updates.
    /// </summary>
    public class TrackedTarget
    {
        private const float VelocitySmoothing = 0.3f;

        public ITargetable Targetable { get; }

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 Forward => Targetable.Transform.forward;
        public float Speed => Velocity.magnitude;

        private bool hasSample;

        public TrackedTarget(ITargetable targetable)
        {
            Targetable = targetable;
            Position = targetable.Transform.position;
        }

        /// <summary>
        /// False once the target is destroyed or despawned back into its pool.
        /// </summary>
        public bool IsValid
        {
            get
            {
                Transform transform = Targetable?.Transform;
                return transform != null && transform.gameObject.activeInHierarchy;
            }
        }

        public void Update(float simulationDeltaTime)
        {
            Vector3 newPosition = Targetable.Transform.position;
            if (simulationDeltaTime > 0f)
            {
                Vector3 sampledVelocity = (newPosition - Position) / simulationDeltaTime;
                Velocity = hasSample ? Vector3.Lerp(Velocity, sampledVelocity, VelocitySmoothing) : sampledVelocity;
                hasSample = true;
            }
            Position = newPosition;
        }
    }
}
