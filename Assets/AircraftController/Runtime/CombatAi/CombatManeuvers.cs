using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// Flight geometry for combat. Aircraft turn on the horizontal plane and hold altitude on their own,
    /// so everything here works on flattened (XZ) vectors.
    /// </summary>
    public static class CombatManeuvers
    {
        public static Vector3 Flatten(Vector3 vector)
        {
            vector.y = 0f;
            return vector;
        }

        /// <summary>
        /// Turn input in [-1, 1] that steers towards <paramref name="point"/>. Same mapping as the formation AI.
        /// </summary>
        public static float TurnInputTowards(Transform self, Vector3 point)
        {
            Vector3 relative = self.InverseTransformPoint(point);
            float turn = Mathf.Atan2(relative.x, relative.z) / (Mathf.PI * 0.5f);
            return Mathf.Clamp(turn, -1f, 1f);
        }

        /// <summary>
        /// Angle between our nose and <paramref name="point"/> on the horizontal plane, in degrees [0, 180].
        /// </summary>
        public static float AngleOff(Transform self, Vector3 point)
        {
            return Vector3.Angle(Flatten(self.forward), Flatten(point - self.position));
        }

        /// <summary>
        /// Where to fly so that, at <paramref name="ownSpeed"/>, we meet a target moving at a constant velocity.
        /// Falls back to a time based on distance when there is no solution, and never looks further than <paramref name="maxLeadTime"/>.
        /// </summary>
        public static Vector3 LeadPoint(Vector3 ownPosition, float ownSpeed, Vector3 targetPosition, Vector3 targetVelocity, float maxLeadTime)
        {
            Vector3 toTarget = Flatten(targetPosition - ownPosition);
            Vector3 velocity = Flatten(targetVelocity);

            float time = InterceptTime(toTarget, velocity, ownSpeed);
            if (time < 0f)
            {
                time = ownSpeed > 0.01f ? toTarget.magnitude / ownSpeed : 0f;
            }

            time = Mathf.Min(time, maxLeadTime);
            return targetPosition + velocity * time;
        }

        /// <summary>
        /// +1 to turn right, -1 to turn left: away from the side <paramref name="threatPosition"/> is on.
        /// A threat almost dead astern gives a random side, so the break is hard to predict.
        /// </summary>
        public static float TurnDirectionAwayFrom(Transform self, Vector3 threatPosition)
        {
            Vector3 local = self.InverseTransformPoint(threatPosition);
            // Within about 6 degrees of our tail either side is as good as the other.
            if (Mathf.Abs(local.x) < Mathf.Abs(local.z) * 0.1f)
            {
                return UnityEngine.Random.value < 0.5f ? -1f : 1f;
            }
            return local.x < 0f ? 1f : -1f;
        }

        /// <summary>
        /// Smallest positive t with |toTarget + velocity * t| == speed * t, or -1 when there is none.
        /// </summary>
        private static float InterceptTime(Vector3 toTarget, Vector3 velocity, float speed)
        {
            float a = Vector3.Dot(velocity, velocity) - speed * speed;
            float b = 2f * Vector3.Dot(toTarget, velocity);
            float c = Vector3.Dot(toTarget, toTarget);

            if (Mathf.Abs(a) < 0.0001f)
            {
                return Mathf.Abs(b) < 0.0001f ? -1f : PositiveOrNone(-c / b);
            }

            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f)
            {
                return -1f;
            }

            float root = Mathf.Sqrt(discriminant);
            float t1 = (-b - root) / (2f * a);
            float t2 = (-b + root) / (2f * a);

            if (t1 > 0f && t2 > 0f)
            {
                return Mathf.Min(t1, t2);
            }
            return PositiveOrNone(Mathf.Max(t1, t2));
        }

        private static float PositiveOrNone(float t)
        {
            return t > 0f ? t : -1f;
        }
    }
}
