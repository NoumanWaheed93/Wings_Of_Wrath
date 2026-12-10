using UnityEngine;

namespace AircraftController
{
    /// <summary>
    /// Speed control for holding a point that moves with another aircraft, e.g. a slot in a formation
    /// or the six o'clock of a target. Closes in at full speed, then matches the followed speed in time
    /// to arrive without overshooting, using the airbrake when normal deceleration is not enough.
    /// </summary>
    public static class FollowSpeedUtility
    {
        /// <param name="self">The aircraft being controlled. Its airbrake is set as a side effect.</param>
        /// <param name="targetPosition">The point to hold.</param>
        /// <param name="followedPosition">Position of whatever the point moves with.</param>
        /// <param name="followedVelocity">Velocity of whatever the point moves with.</param>
        /// <returns>The desired speed for <paramref name="self"/>.</returns>
        public static float GetSpeedToFollow(IAircraft self, Vector3 targetPosition, Vector3 followedPosition, Vector3 followedVelocity)
        {
            Transform transform = self.Transform;
            Debug.DrawLine(transform.position, targetPosition, Color.white);

            float forwardDistanceToTargetPos = Vector3.Dot(targetPosition - transform.position, transform.forward);
            float followedSpeed = followedVelocity.magnitude;

            Vector3 relativeVelocity = self.Velocity - followedVelocity;
            float closureSpeed = RelativeVelocityUtility.CalculateClosureSpeed(followedPosition, transform.position, relativeVelocity);

            float throttleRequiredForTargetSpeed = self.GetRequiredThrottleForSpeed(followedSpeed);

            float decelerationAtTargetSpeed = Mathf.Lerp(self.MovementHandler.AerodynamicMovementData.maxDeceleration, 0, throttleRequiredForTargetSpeed);
            float distanceThatCanBeCoveredUntilZeroRelSpeed = RelativeVelocityUtility.GetDistanceToReachSpeed(closureSpeed, 0, -decelerationAtTargetSpeed);

            //Guzara if statement below, with guzara jugaar
            if (forwardDistanceToTargetPos < -1f)
            {
                self.MovementHandler.SetBrake(0.5f); //Airbrake -> 0.5f, Wheel brake -> 1f
                return self.MovementHandler.AerodynamicMovementData.lowAirSpeed;
            }

            /* If currSpeed is higher than the target speed and the aircraft can reach
             the target position by normal deceleration
             {Decelerate} */
            if (self.MovementHandler.CurrSpeed > followedSpeed &&
                distanceThatCanBeCoveredUntilZeroRelSpeed > forwardDistanceToTargetPos - 0.1f)
            {
                //--To Do : Set lower desired speed when the zero rel speed distance is too big --//

                if (distanceThatCanBeCoveredUntilZeroRelSpeed - forwardDistanceToTargetPos > 3)
                {
                    //hit the brakes
                    self.MovementHandler.SetBrake(0.5f); //Airbrake -> 0.5f, Wheel brake -> 1f
                }
                else
                {
                    self.MovementHandler.SetBrake(0);
                }
                return followedSpeed;
            }

            self.MovementHandler.SetBrake(0);
            return self.MovementHandler.AerodynamicMovementData.maxSpeed;
        }
    }
}
